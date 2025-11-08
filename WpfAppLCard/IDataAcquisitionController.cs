using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WpfAppLCard
{	
		public interface IDataAcquisitionController : IDisposable
		{
			event Action<double[]> DataProcessed;
			event Action<string> StatusChanged;
			event Action<object> ErrorOccurred;

			bool FindSerialNumbers();
			string[] GetSerialNumbers();
			bool CreateHandle();
			bool CreateConnection(int serialId);
			bool EnableStreams();
			void StartAcquisition();
			void StopAcquisition();
		}	
}
