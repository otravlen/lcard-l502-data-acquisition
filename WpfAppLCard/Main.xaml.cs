using System;
using System.Windows;

namespace WpfAppLCard
{
	/// <summary>
	/// Логика взаимодействия для MainWindow.xaml
	/// </summary>
	public partial class MainWindow : Window
	{
		public static IDataAcquisitionController Controller { get; private set; }

		public MainWindow()
		{
			InitializeComponent();


			#if DEBUG
					Controller = new MockController(); 
					StatusText.Text = "ТЕСТОВЫЙ РЕЖИМ - Mock Controller";
			#else
					Controller = new Controller();
					StatusText.Text = "Режим работы с L502";
			#endif

			Controller.DataProcessed += OnDataProcessed;
			Controller.StatusChanged += OnStatusChanged;
			Controller.ErrorOccurred += OnErrorOccurred;
		}

		private void FindBtn_Click(object sender, RoutedEventArgs e)
		{
			if (Controller.FindSerialNumbers())
			{
				// Получаем серийные номера и заполняем комбобокс
				var devices = Controller.GetSerialNumbers(); 
				DevicesCombo.ItemsSource = devices;
				if (devices.Length > 0)
				{
					DevicesCombo.SelectedIndex = 0;
					ConnectBtn.IsEnabled = true;
				}
			}
		}

		private void ConnectBtn_Click(object sender, RoutedEventArgs e)
		{
			if (DevicesCombo.SelectedIndex >= 0)
			{
				Controller.CreateHandle();
				if (Controller.CreateConnection(DevicesCombo.SelectedIndex))
				{
					if (Controller.EnableStreams())
					{
						StartBtn.IsEnabled = true;
						StatusText.Text = "Устройство готово к работе";
					}
				}
			}
		}

		private void StartBtn_Click(object sender, RoutedEventArgs e)
		{
			Controller.StartAcquisition();
			StartBtn.IsEnabled = false;
			StopBtn.IsEnabled = true;
		}

		private void StopBtn_Click(object sender, RoutedEventArgs e)
		{
			Controller.StopAcquisition();
			StartBtn.IsEnabled = true;
			StopBtn.IsEnabled = false;
		}

		private void OnDataProcessed(double[] channelData)
		{
			Dispatcher.Invoke(() =>
			{
				Channel1.Text = $"Канал 1: {channelData[0]:F4} В";
				Channel2.Text = $"Канал 2: {channelData[1]:F4} В";
				Channel3.Text = $"Канал 3: {channelData[2]:F4} В";
				Channel4.Text = $"Канал 4: {channelData[3]:F4} В";
				Channel5.Text = $"Канал 5: {channelData[4]:F4} В";
			});
		}

		private void OnStatusChanged(string status)
		{
			Dispatcher.Invoke(() => StatusText.Text = status);
		}

		protected override void OnClosed(EventArgs e)
		{
			Controller?.Dispose();
			base.OnClosed(e);
		}

		private void OnErrorOccurred(object error)
		{
			Dispatcher.Invoke(() =>
				MessageBox.Show($"Ошибка L502: {error}", "Ошибка устройства"));
		}
	}
}