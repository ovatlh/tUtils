#if ANDROID
using Android.Hardware.Camera2;
#elif IOS || MACCATALYST
using AVFoundation;
#endif

namespace app.Services;

/// <summary>
/// Enciende y apaga el flash (linterna) del dispositivo.
/// <see cref="IsSupported"/> se detecta al crear el servicio: es <c>true</c> solo
/// si el dispositivo tiene un flash que la plataforma puede controlar.
/// </summary>
public sealed class FlashlightService : IDisposable
{
    public bool IsSupported { get; }

    public bool IsOn { get; private set; }

    public FlashlightService()
    {
        try
        {
            IsSupported = DetectTorch();
        }
        catch
        {
            // Si la plataforma no permite consultar el hardware, no hay flash.
            IsSupported = false;
        }
    }

    /// <summary>
    /// Enciende o apaga el flash. Devuelve <c>true</c> si el estado se aplicó.
    /// </summary>
    public async Task<bool> SetOnAsync(bool on)
    {
        if (!IsSupported)
            return false;

        if (on == IsOn)
            return true;

        bool ok;
        try
        {
            ok = on ? await TurnOnAsync() : TurnOff();
        }
        catch
        {
            ok = false;
        }

        if (ok)
            IsOn = on;

        return ok;
    }

    public void Dispose()
    {
        if (IsOn)
        {
            try
            {
                TurnOff();
            }
            catch
            {
                // La aplicación está cerrando: no hay nada más que hacer.
            }

            IsOn = false;
        }
    }

#if ANDROID
    private CameraManager? _cameraManager;
    private string? _cameraId;

    private bool DetectTorch()
    {
        // CameraManager.SetTorchMode existe desde Android 6 (API 23).
        if (!OperatingSystem.IsAndroidVersionAtLeast(23))
            return false;

        _cameraManager = Android.App.Application.Context.GetSystemService(
            Android.Content.Context.CameraService) as CameraManager;

        if (_cameraManager is null)
            return false;

        string? fallbackId = null;

        foreach (string id in _cameraManager.GetCameraIdList())
        {
            CameraCharacteristics characteristics = _cameraManager.GetCameraCharacteristics(id);

            if (characteristics.Get(CameraCharacteristics.FlashInfoAvailable) is not Java.Lang.Boolean flash ||
                !flash.BooleanValue())
                continue;

            fallbackId ??= id;

            // Se prefiere la cámara trasera, que es la que suele llevar el flash.
            if (characteristics.Get(CameraCharacteristics.LensFacing) is Java.Lang.Integer facing &&
                facing.IntValue() == (int)LensFacing.Back)
            {
                _cameraId = id;
                return true;
            }
        }

        _cameraId = fallbackId;
        return fallbackId is not null;
    }

    private Task<bool> TurnOnAsync()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(23) || _cameraManager is null || _cameraId is null)
            return Task.FromResult(false);

        _cameraManager.SetTorchMode(_cameraId, true);
        return Task.FromResult(true);
    }

    private bool TurnOff()
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(23) || _cameraManager is null || _cameraId is null)
            return false;

        _cameraManager.SetTorchMode(_cameraId, false);
        return true;
    }
#elif IOS || MACCATALYST
    private AVCaptureDevice? _device;

    private bool DetectTorch()
    {
        _device = AVCaptureDevice.GetDefaultDevice(AVMediaTypes.Video);
        return _device is { HasTorch: true, TorchAvailable: true };
    }

    private Task<bool> TurnOnAsync()
    {
        if (_device is null || !_device.HasTorch || !_device.TorchAvailable)
            return Task.FromResult(false);

        bool locked = false;
        try
        {
            if (!_device.LockForConfiguration(out _))
                return Task.FromResult(false);

            locked = true;
            _device.TorchMode = AVCaptureTorchMode.On;
            _device.UnlockForConfiguration();
            locked = false;
            return Task.FromResult(true);
        }
        finally
        {
            if (locked)
            {
                try
                {
                    _device.UnlockForConfiguration();
                }
                catch
                {
                    // Se ignora: el bloqueo ya no es utilizable.
                }
            }
        }
    }

    private bool TurnOff()
    {
        if (_device is null)
            return false;

        bool locked = false;
        try
        {
            if (!_device.LockForConfiguration(out _))
                return false;

            locked = true;
            _device.TorchMode = AVCaptureTorchMode.Off;
            _device.UnlockForConfiguration();
            locked = false;
            return true;
        }
        finally
        {
            if (locked)
            {
                try
                {
                    _device.UnlockForConfiguration();
                }
                catch
                {
                    // Se ignora: el bloqueo ya no es utilizable.
                }
            }
        }
    }
#else
    // Windows de escritorio y otras plataformas sin linterna: solo queda la pantalla.
    private bool DetectTorch() => false;

    private Task<bool> TurnOnAsync() => Task.FromResult(false);

    private bool TurnOff() => false;
#endif
}
