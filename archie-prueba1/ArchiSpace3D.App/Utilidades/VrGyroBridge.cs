using System.Globalization;
#if ANDROID
using Android.Content;
using Android.Hardware;
using Android.Runtime;
#endif

namespace ArchiSpace3D.Helpers;

/// <summary>
/// Puente de orientación nativo (~60 Hz) para recorrido VR 1ª persona y Medición AR,
/// evitando el bloqueo de DeviceOrientation en contextos file:// de WebView Android.
/// Prioriza rotación 9-ejes y activa respaldo automático Acelerómetro + Magnetómetro si falla.
/// </summary>
public sealed class VrGyroBridge : IDisposable
{
    private readonly WebView _webView;
    private bool _running;
    private long _lastDispatchMs;
    private int _screenDeg;
    private bool _displaySubscribed;
    private bool _receivedSample;
    private int _sessionToken;
    private string _activeSource = "none";

#if ANDROID
    private SensorManager? _sensorManager;
    private Sensor? _primarySensor;
    private Sensor? _accelSensor;
    private Sensor? _magSensor;
    private NativeListener? _primaryListener;
    private NativeListener? _fallbackListener;
    private readonly float[] _accel = new float[3];
    private readonly float[] _mag = new float[3];
    private bool _hasAccel;
    private bool _hasMag;
    private bool _fallbackActive;
    private readonly float[] _rotMat = new float[9];
#else
    private bool _mauiSubscribed;
#endif

    public VrGyroBridge(WebView webView)
    {
        _webView = webView;
    }

    public string ActiveSource => _activeSource;

    public void Start()
    {
        if (_running) return;
        _running = true;
        _receivedSample = false;
        _lastDispatchMs = 0;
        int token = ++_sessionToken;
        RefreshScreenDegrees();

        try
        {
            if (!_displaySubscribed)
            {
                DeviceDisplay.Current.MainDisplayInfoChanged += OnDisplayInfoChanged;
                _displaySubscribed = true;
            }
        }
        catch { }

#if ANDROID
        _hasAccel = false;
        _hasMag = false;
        _fallbackActive = false;

        try
        {
            var ctx = Android.App.Application.Context;
            _sensorManager = ctx.GetSystemService(Context.SensorService) as SensorManager;
            if (_sensorManager != null)
            {
                // 9 ejes (gravedad + norte + giroscopio) evita deriva lateral de GameRotationVector.
                var rotVec = _sensorManager.GetDefaultSensor(SensorType.RotationVector);
                var gameVec = _sensorManager.GetDefaultSensor(SensorType.GameRotationVector);
                var geoVec = _sensorManager.GetDefaultSensor(SensorType.GeomagneticRotationVector);

                _primarySensor = rotVec ?? gameVec ?? geoVec;
                _activeSource = _primarySensor == null
                    ? "accel-mag"
                    : _primarySensor.Type switch
                    {
                        SensorType.RotationVector => "rotation-9axis",
                        SensorType.GameRotationVector => "game-6axis",
                        SensorType.GeomagneticRotationVector => "geomag-fusion",
                        _ => "rotation-vector"
                    };

                if (_primarySensor != null)
                {
                    _primaryListener = new NativeListener(OnPrimaryRotationChanged);
                    bool ok = _sensorManager.RegisterListener(_primaryListener, _primarySensor, SensorDelay.Game);
                    if (!ok)
                    {
                        UnregisterPrimary();
                        ActivateAccelMagFallback();
                    }
                    else
                    {
                        DispatchMeta(_activeSource);
                        // Si el HAL no emite muestras en 450 ms (ej. dispositivo sin giroscopio real), conmuta a Acel+Mag.
                        _ = Task.Delay(450).ContinueWith(_ =>
                        {
                            if (!_running || _sessionToken != token || _receivedSample) return;
                            MainThread.BeginInvokeOnMainThread(() =>
                            {
                                if (_running && _sessionToken == token && !_receivedSample)
                                    ActivateAccelMagFallback();
                            });
                        });
                    }
                }
                else
                {
                    ActivateAccelMagFallback();
                }
            }
        }
        catch
        {
            _activeSource = "touch-fallback";
            DispatchMeta(_activeSource);
        }
#else
        try
        {
            if (OrientationSensor.Default.IsSupported)
            {
                _activeSource = "maui-orientation";
                DispatchMeta(_activeSource);
                OrientationSensor.Default.ReadingChanged += OnMauiOrientationChanged;
                _mauiSubscribed = true;
                if (!OrientationSensor.Default.IsMonitoring)
                    OrientationSensor.Default.Start(SensorSpeed.Game);
            }
            else
            {
                _activeSource = "touch-fallback";
                DispatchMeta(_activeSource);
            }
        }
        catch { }
#endif
    }

    public void Stop()
    {
        if (!_running) return;
        _running = false;
        _sessionToken++;
        _activeSource = "stopped";

        try
        {
            if (_displaySubscribed)
            {
                DeviceDisplay.Current.MainDisplayInfoChanged -= OnDisplayInfoChanged;
                _displaySubscribed = false;
            }
        }
        catch { }

#if ANDROID
        UnregisterPrimary();
        UnregisterFallback();
        _fallbackActive = false;
#else
        try
        {
            if (_mauiSubscribed)
            {
                OrientationSensor.Default.ReadingChanged -= OnMauiOrientationChanged;
                _mauiSubscribed = false;
            }
            if (OrientationSensor.Default.IsMonitoring)
                OrientationSensor.Default.Stop();
        }
        catch { }
#endif
    }

    public void Dispose() => Stop();

    private void OnDisplayInfoChanged(object? sender, DisplayInfoChangedEventArgs e) =>
        _screenDeg = MapRotation(e.DisplayInfo.Rotation);

    private void RefreshScreenDegrees()
    {
        try { _screenDeg = MapRotation(DeviceDisplay.Current.MainDisplayInfo.Rotation); }
        catch { _screenDeg = 0; }
    }

    private static int MapRotation(DisplayRotation rotation) => rotation switch
    {
        DisplayRotation.Rotation90 => 90,
        DisplayRotation.Rotation180 => 180,
        DisplayRotation.Rotation270 => 270,
        _ => 0
    };

    private void DispatchMeta(string source)
    {
        if (!_running) return;
        string js = $"if(window.onNativeGyroMeta) window.onNativeGyroMeta('{source}');";
        ExecuteJsOnUi(js);
    }

    private void DispatchQuaternion(float qx, float qy, float qz, float qw)
    {
        if (!_running) return;
        long now = Environment.TickCount64;
        if (now - _lastDispatchMs < 16) return;
        _lastDispatchMs = now;
        _receivedSample = true;

        var (nx, ny, nz, nw) = GyroMathHelper.NormalizeQuaternion(qx, qy, qz, qw);
        string js = string.Format(
            CultureInfo.InvariantCulture,
            "if(window.onNativeGyroQuat) window.onNativeGyroQuat({0:F5},{1:F5},{2:F5},{3:F5},{4});",
            nx, ny, nz, nw, _screenDeg);

        ExecuteJsOnUi(js);
    }

    private void ExecuteJsOnUi(string js)
    {
        void RunOnUi()
        {
            if (!_running) return;
            try
            {
#if ANDROID
                if (_webView.Handler?.PlatformView is Android.Webkit.WebView androidWeb)
                {
                    androidWeb.EvaluateJavascript(js, null);
                    return;
                }
#endif
                _ = _webView.EvaluateJavaScriptAsync($"void((function(){{ {js} }})());");
            }
            catch { }
        }

        if (MainThread.IsMainThread) RunOnUi();
        else MainThread.BeginInvokeOnMainThread(RunOnUi);
    }

#if ANDROID
    private void UnregisterPrimary()
    {
        try
        {
            if (_sensorManager != null && _primaryListener != null)
                _sensorManager.UnregisterListener(_primaryListener);
            _primaryListener?.Dispose();
        }
        catch { }
        _primaryListener = null;
        _primarySensor = null;
    }

    private void UnregisterFallback()
    {
        try
        {
            if (_sensorManager != null && _fallbackListener != null)
                _sensorManager.UnregisterListener(_fallbackListener);
            _fallbackListener?.Dispose();
        }
        catch { }
        _fallbackListener = null;
        _accelSensor = null;
        _magSensor = null;
    }

    private void ActivateAccelMagFallback()
    {
        if (!_running || _fallbackActive || _sensorManager == null) return;
        _fallbackActive = true;

        try
        {
            _accelSensor = _sensorManager.GetDefaultSensor(SensorType.Accelerometer);
            _magSensor = _sensorManager.GetDefaultSensor(SensorType.MagneticField);

            if (_accelSensor == null || _magSensor == null)
            {
                _activeSource = "touch-fallback";
                DispatchMeta(_activeSource);
                return;
            }

            _activeSource = "accel-mag";
            DispatchMeta(_activeSource);
            _fallbackListener = new NativeListener(OnFallbackSensorChanged);
            _sensorManager.RegisterListener(_fallbackListener, _accelSensor, SensorDelay.Game);
            _sensorManager.RegisterListener(_fallbackListener, _magSensor, SensorDelay.Game);
        }
        catch
        {
            _activeSource = "touch-fallback";
            DispatchMeta(_activeSource);
        }
    }

    private void OnPrimaryRotationChanged(SensorEvent? e)
    {
        if (!_running || e?.Values == null || e.Values.Count < 3) return;
        Span<float> rv = stackalloc float[Math.Min(5, e.Values.Count)];
        for (int i = 0; i < rv.Length; i++) rv[i] = e.Values[i];
        var (qx, qy, qz, qw) = GyroMathHelper.FromRotationVector(rv);
        DispatchQuaternion(qx, qy, qz, qw);
    }

    private void OnFallbackSensorChanged(SensorEvent? e)
    {
        if (!_running || e?.Sensor == null || e.Values == null || e.Values.Count < 3) return;
        Span<float> sample = stackalloc float[3] { e.Values[0], e.Values[1], e.Values[2] };

        if (e.Sensor.Type == SensorType.Accelerometer)
        {
            if (!_hasAccel) { sample.CopyTo(_accel); _hasAccel = true; }
            else GyroMathHelper.LowPassFilter3(_accel, sample, 0.22f);
        }
        else if (e.Sensor.Type == SensorType.MagneticField)
        {
            if (!_hasMag) { sample.CopyTo(_mag); _hasMag = true; }
            else GyroMathHelper.LowPassFilter3(_mag, sample, 0.22f);
        }

        if (_hasAccel && _hasMag && SensorManager.GetRotationMatrix(_rotMat, null, _accel, _mag))
        {
            var (qx, qy, qz, qw) = GyroMathHelper.RotationMatrixToQuaternion(_rotMat);
            DispatchQuaternion(qx, qy, qz, qw);
        }
    }

    private sealed class NativeListener : Java.Lang.Object, ISensorEventListener
    {
        private readonly Action<SensorEvent?> _onChanged;
        public NativeListener(Action<SensorEvent?> onChanged) => _onChanged = onChanged;
        public void OnAccuracyChanged(Sensor? sensor, [GeneratedEnum] SensorStatus accuracy) { }
        public void OnSensorChanged(SensorEvent? e) => _onChanged(e);
    }
#else
    private void OnMauiOrientationChanged(object? sender, OrientationSensorChangedEventArgs e)
    {
        var q = e.Reading.Orientation;
        DispatchQuaternion(q.X, q.Y, q.Z, q.W);
    }
#endif
}
