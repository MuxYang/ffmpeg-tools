namespace FFmpegTools.Utils;

/// <summary>
/// ETA predictor using Exponential Moving Average with outlier detection for smooth estimates.
/// </summary>
public class EtaCalculator
{
    private readonly double _alpha;
    private double _smoothedSpeed;
    private DateTime _lastUpdate;
    private double _lastProgress;
    private bool _initialized;
    private int _sampleCount;
    private double _speedVariance;
    private double _lastValidSpeed;

    /// <param name="alpha">Smoothing factor (0-1). Lower = smoother but slower to react. Default 0.08.</param>
    public EtaCalculator(double alpha = 0.08)
    {
        _alpha = Math.Clamp(alpha, 0.01, 1.0);
        _lastValidSpeed = 0;
    }

    /// <summary>
    /// Update with current progress (0.0 ~ 1.0) and return predicted ETA.
    /// </summary>
    public TimeSpan? Update(double progress)
    {
        if (progress is <= 0 or > 1.0) return null;

        var now = DateTime.UtcNow;

        if (!_initialized)
        {
            _lastUpdate = now;
            _lastProgress = progress;
            _initialized = true;
            _sampleCount = 0;
            _speedVariance = 0;
            return null;
        }

        var elapsed = (now - _lastUpdate).TotalSeconds;
        if (elapsed < 0.3) // Skip updates that are too frequent
        {
            return _smoothedSpeed > 1e-8
                ? ClampEta((1.0 - progress) / _smoothedSpeed)
                : null;
        }

        var progressDelta = progress - _lastProgress;
        if (progressDelta < 0) progressDelta = 0; // Progress should not go backwards

        var currentSpeed = progressDelta / elapsed;

        _sampleCount++;

        // Detect and filter out outliers
        bool isOutlier = false;
        if (_sampleCount > 3 && _speedVariance > 0)
        {
            var deviations = Math.Abs(currentSpeed - _lastValidSpeed) / (_speedVariance + 0.001);
            if (deviations > 3.0) // More than 3 standard deviations
            {
                isOutlier = true;
            }
        }

        if (!isOutlier && currentSpeed > 0)
        {
            _lastValidSpeed = currentSpeed;

            if (_sampleCount <= 5)
            {
                // Use simple average for first few samples (cold start)
                _smoothedSpeed = _smoothedSpeed == 0 ? currentSpeed
                    : (_smoothedSpeed * (_sampleCount - 1) + currentSpeed) / _sampleCount;
                _speedVariance = _speedVariance == 0 ? currentSpeed * 0.1
                    : (_speedVariance * (_sampleCount - 1) + Math.Abs(currentSpeed - _smoothedSpeed)) / _sampleCount;
            }
            else
            {
                // EMA for subsequent samples with lower alpha for smoother transitions
                var alpha = _alpha;
                _smoothedSpeed = alpha * currentSpeed + (1 - alpha) * _smoothedSpeed;
                
                // Update variance for outlier detection
                var deviation = Math.Abs(currentSpeed - _smoothedSpeed);
                _speedVariance = _alpha * deviation + (1 - _alpha) * _speedVariance;
            }
        }

        _lastUpdate = now;
        _lastProgress = progress;

        if (_smoothedSpeed < 1e-8) return null;

        return ClampEta((1.0 - progress) / _smoothedSpeed);
    }

    private static TimeSpan? ClampEta(double seconds)
    {
        if (seconds < 0 || double.IsNaN(seconds) || double.IsInfinity(seconds))
            return null;
        if (seconds > 86400 * 7) // Cap at 7 days
            return null;
        return TimeSpan.FromSeconds(seconds);
    }

    public void Reset()
    {
        _smoothedSpeed = 0;
        _lastValidSpeed = 0;
        _speedVariance = 0;
        _initialized = false;
        _sampleCount = 0;
    }
}
