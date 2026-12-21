using System;
using System.Threading;
using System.Threading.Tasks;
using IoTSmartBuilding.Dao;
using IoTSmartBuilding.Entities;
using IoTSmartBuilding.Exceptions;

namespace IoTSmartBuilding.Main
{
    public sealed class ReadingSimulator : IDisposable
    {
        private readonly object _sync = new object();
        private readonly Func<ISmartBuildingService> _serviceFactory;
        private readonly int _deviceId;
        private readonly TimeSpan _interval;
        private CancellationTokenSource? _cancellation;
        private Task? _simulationTask;
        private Action<Reading>? _readingSaved;
        private Action<Exception>? _errorOccurred;
        private int _savedReadingCount;

        public ReadingSimulator(Func<ISmartBuildingService> serviceFactory, int deviceId, int intervalSeconds)
        {
            if (deviceId <= 0)
                throw new ArgumentOutOfRangeException(nameof(deviceId), "Device ID must be positive.");
            if (intervalSeconds <= 0 || intervalSeconds > TimeSpan.FromMilliseconds(int.MaxValue).TotalSeconds)
                throw new ArgumentOutOfRangeException(nameof(intervalSeconds), "Interval must be positive and within the supported timer range.");

            _serviceFactory = serviceFactory ?? throw new ArgumentNullException(nameof(serviceFactory));
            _deviceId = deviceId;
            _interval = TimeSpan.FromSeconds(intervalSeconds);
        }

        public int SavedReadingCount => Volatile.Read(ref _savedReadingCount);

        public void Start(Action<Reading> readingSaved, Action<Exception> errorOccurred)
        {
            if (readingSaved == null)
                throw new ArgumentNullException(nameof(readingSaved));
            if (errorOccurred == null)
                throw new ArgumentNullException(nameof(errorOccurred));

            lock (_sync)
            {
                if (_simulationTask != null)
                    throw new InvalidOperationException("This reading simulator has already been started.");

                _readingSaved = readingSaved;
                _errorOccurred = errorOccurred;
                _cancellation = new CancellationTokenSource();
                _simulationTask = Task.Run(() => RunAsync(_cancellation.Token));
            }
        }

        public async Task StopAsync()
        {
            Task? task;
            lock (_sync)
            {
                _cancellation?.Cancel();
                task = _simulationTask;
            }

            if (task != null)
                await task.ConfigureAwait(false);

            lock (_sync)
            {
                _cancellation?.Dispose();
                _cancellation = null;
                _simulationTask = null;
            }
        }

        private async Task RunAsync(CancellationToken cancellationToken)
        {
            ISmartBuildingService service;
            try
            {
                service = _serviceFactory();
            }
            catch (Exception ex)
            {
                _errorOccurred?.Invoke(ex);
                return;
            }

            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    try
                    {
                        await Task.Delay(_interval, cancellationToken).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                    {
                        break;
                    }

                    if (cancellationToken.IsCancellationRequested)
                        break;

                    try
                    {
                        var readings = service.GenerateSampleReadings(_deviceId, 1);
                        if (readings.Count != 1 || readings[0].ReadingId <= 0)
                            throw new InvalidOperationException("The reading service did not confirm a saved reading.");

                        Interlocked.Increment(ref _savedReadingCount);
                        _readingSaved?.Invoke(readings[0]);
                    }
                    catch (Exception ex)
                    {
                        _errorOccurred?.Invoke(ex);
                        if (ex is RecordNotFoundException)
                            break;
                    }
                }
            }
            finally
            {
                if (service is IDisposable disposable)
                    disposable.Dispose();
            }
        }

        public void Dispose()
        {
            StopAsync().GetAwaiter().GetResult();
        }
    }
}
