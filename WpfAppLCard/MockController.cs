using System;
using System.Threading;
using System.Timers;


namespace WpfAppLCard
{
	public class MockController : IDataAcquisitionController, IDisposable
	{
		private const int CHANNEL_COUNT = 5;
		private System.Timers.Timer _dataTimer;
		private Random _random = new Random();
		private bool _isAcquiring = false;

		public event Action<double[]> DataProcessed;
		public event Action<string> StatusChanged;
		public event Action<object> ErrorOccurred; // object вместо lpcie.Errs

		public MockController()
		{
			StatusChanged?.Invoke("Mock: Контроллер создан");
		}

		public bool FindSerialNumbers()
		{
			StatusChanged?.Invoke("Mock: Поиск устройств...");
			Thread.Sleep(1000); // Имитация задержки поиска

			// Возвращаем true как будто устройства найдены
			StatusChanged?.Invoke("Mock: Найдено 2 тестовых устройства");
			return true;
		}

		public string[] GetSerialNumbers()
		{
			// Возвращаем тестовые серийные номера
			return new string[]
			{
			"L502-12345 (PCIe)",
			"L502-67890 (USB)"
			};
		}

		public bool CreateHandle()
		{
			StatusChanged?.Invoke("Mock: Handle создан");
			return true;
		}

		public bool CreateConnection(int serialId)
		{
			StatusChanged?.Invoke($"Mock: Подключено к устройству {serialId}");
			return true;
		}

		public bool EnableStreams()
		{
			StatusChanged?.Invoke("Mock: Потоки данных включены");
			return true;
		}

		public void StartAcquisition()
		{
			if (_isAcquiring) return;

			_isAcquiring = true;
			StatusChanged?.Invoke("Mock: Сбор данных запущен");

			// Запускаем генерацию тестовых данных
			_dataTimer = new System.Timers.Timer(100); // 10 раз в секунду
			_dataTimer.Elapsed += GenerateTestData;
			_dataTimer.Start();
		}

		private void GenerateTestData(object sender, ElapsedEventArgs e)
		{
			if (!_isAcquiring) return;

			var testData = new double[CHANNEL_COUNT];
			var timestamp = DateTime.Now;

			// Генерируем "реалистичные" тестовые данные
			for (int i = 0; i < CHANNEL_COUNT; i++)
			{
				testData[i] = GenerateChannelSignal(i, timestamp);
			}

			DataProcessed?.Invoke(testData);
		}

		private double GenerateChannelSignal(int channel, DateTime timestamp)
		{
			double time = timestamp.Second + timestamp.Millisecond / 1000.0;

			// Разные сигналы для каждого канала (совместимо с C# 7.3)
			switch (channel)
			{
				case 0:
				return 2.5 + 2.0 * Math.Sin(2 * Math.PI * 0.5 * time);     // Синус 0.5 Гц
				case 1:
				return 1.0 + 0.5 * Math.Sin(2 * Math.PI * 2.0 * time);     // Синус 2.0 Гц  
				case 2:
				return 3.0 + _random.NextDouble() - 0.5;                   // Шум
				case 3:
				return 2.0 + 1.5 * (timestamp.Millisecond % 1000 > 500 ? 1 : -1); // Меандр
				case 4:
				return 1.5 + 0.8 * Math.Sin(2 * Math.PI * 1.0 * time) + 0.3 * _random.NextDouble(); // Синус + шум
				default:
				return 0.0;
			}
		}

		public void StopAcquisition()
		{
			_isAcquiring = false;
			_dataTimer?.Stop();
			StatusChanged?.Invoke("Mock: Сбор данных остановлен");
		}

		public void Dispose()
		{
			StopAcquisition();
			_dataTimer?.Dispose();
		}
	}
}
