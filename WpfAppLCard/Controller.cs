using x502api;
using lpcieapi;
using System;
using System.Runtime.InteropServices;
using System.Xml.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Threading;


namespace WpfAppLCard
{
	public class Controller : IDisposable, IDataAcquisitionController
	{
		private const int CHANNEL_COUNT = 5;

		X502.DevRec[] devrecs;
		private X502 _handle;

		private const uint RECV_BUF_SIZE = 8 * 1024 * 1024;
		private const uint RECV_TOUT = 250;

		private UInt32[] _rcvBuf; //буфер для сырых данных
		private double[] _adcData; //буфер обработанных данных

		bool reqStop; // запрос на останов потока сбора данных

		UInt32[] dinData; // буфер для отсчетов цифровых входов 
		UInt32 adcSize, dinSize; // размер действительных данных в adcData и dinData 
		UInt32 firstLch; // номер логического канала,  которому соответствует отсчет в adcData[0] 

		public event Action<double[]> DataProcessed;
		public event Action<string> StatusChanged;
		public event Action<object> ErrorOccurred;

		private Thread _acquisitionThread;
		private bool _threadRunning;


		public bool FindSerialNumbers() //получение списка серийных номеров
		{
			try
			{
				X502.DevRec[] pci_devrecs;
				X502.DevRec[] usb_devrecs;
				Int32 res = L502.GetDevRecordsList(out pci_devrecs, 0);
				res = E502.UsbGetDevRecordsList(out usb_devrecs, 0);

				devrecs = new X502.DevRec[pci_devrecs.Length + usb_devrecs.Length];
				pci_devrecs.CopyTo(devrecs, 0);
				usb_devrecs.CopyTo(devrecs, pci_devrecs.Length);
				
				return true; 
			}
			catch (Exception ex)
			{
				return false;
			}
		}

		public string[] GetSerialNumbers()
		{
			if (devrecs == null) return new string[0];

			var serials = new string[devrecs.Length];
			for (int i = 0; i < devrecs.Length; i++)
			{
				serials[i] = $"{devrecs[i].Serial} ({devrecs[i].DevName})";
			}
			return serials;
		}

		public bool CreateHandle()
		{
			if (_handle != null)
			{
				//FreeHandle(); 
			}

			_handle = X502.Create("L502");

			return _handle != null;
		}

		public bool CreateConnection(int serialId)
		{
			try
			{
				_handle.Open(devrecs[serialId]);
				return true;
			}
			catch (Exception ex)
			{
				return false;
			}
		}

		public bool EnableStreams()
		{
			try
			{
				_handle.LChannelCount = CHANNEL_COUNT;

				for (int i = 0; i < CHANNEL_COUNT; i++)
				{
					_handle.SetLChannel((uint)i, (uint)i, X502.LchMode.DIFF, X502.AdcRange.RANGE_05, 0);
				}

				double freqAcq = 1000; 
				double freqLch = 1000;
				_handle.SetAdcFreq(ref freqAcq, ref freqLch);
				
				_handle.SyncMode = X502.Sync.INTERNAL;
				_handle.SyncStartMode = X502.Sync.INTERNAL;

				_handle.Configure(0);

				_handle.StreamsEnable(X502.Streams.ADC);				
				return true;
			}
			catch
			{
				return false;
			}
		}

		public bool ReadData()
		{
			_handle.Recv(_rcvBuf, RECV_BUF_SIZE, RECV_TOUT);
			return true;
		}

		public void ProcessData()
		{
			reqStop = false;
			
			lpcie.Errs err = _handle.StreamsStart();
			if (err == lpcie.Errs.OK)
			{
				
				while (!reqStop && (err == lpcie.Errs.OK)) // выполняем прием пока не произойдет ошибка или не будет запроса на останов от основного приложения 
				{					
					Int32 rcv_size = _handle.Recv(_rcvBuf, RECV_BUF_SIZE, RECV_TOUT);					
					if (rcv_size < 0)
						err = (lpcie.Errs)rcv_size;
					else if (rcv_size > 0)
					{
						
						dinSize = RECV_BUF_SIZE;
						adcSize = RECV_BUF_SIZE;
						
						firstLch = _handle.NextExpectedLchNum;

						err = _handle.ProcessData(_rcvBuf, (uint)rcv_size, X502.ProcFlags.VOLT, //разбираем данные на синхронный ввод и отсчеты АЦП и переводим АЦП в Вольты
							 _adcData, ref adcSize, dinData, ref dinSize);

						var channelData = new double[CHANNEL_COUNT];
						Array.Copy(_adcData, channelData, CHANNEL_COUNT);
						DataProcessed?.Invoke(channelData);
					}
				}

				lpcie.Errs stop_err = _handle.StreamsStop(); //по выходу из цикла отсанавливаем поток.
				if (err == lpcie.Errs.OK)
					err = stop_err;				
			}
			else
			{
				ErrorOccurred?.Invoke(err);
			}
		}

		public void StartAcquisition()
		{
			if (_threadRunning) return;

			_threadRunning = true;
			_acquisitionThread = new Thread(ProcessData);
			_acquisitionThread.Start();

			StatusChanged?.Invoke("Сбор данных запущен");
		}
		

		public void StopAcquisition()
		{
			reqStop = true;
			_acquisitionThread?.Join(2000);
			_threadRunning = false;
			StatusChanged?.Invoke("Сбор данных остановлен");
		}

		public void Dispose()
		{
			StopAcquisition();
			CloseModule();
			ModuleFree();
		}

		public void CloseModule()
		{
			_handle?.Close();
		}

		public void ModuleFree()
		{			
			_handle = null;
		}
	}
}