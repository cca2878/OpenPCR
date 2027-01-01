using Elements.Data;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Elements
{
	public partial class QuestAutoProgressData
	{
		public class ResultData
		{
			[global::OpenPCR.Migration("2886f826-c5eb-4faa-b38f-5e01deb524e6")]
			public ResultData()
			{
				throw new global::OpenPCR.OutOfBoundaryException("Elements.QuestAutoProgressData+ResultData::.ctor(): Native quest progression result production is outside the prepared battle input boundary.");
			}
		}

		private Dictionary<int, ResultData> resultDataDic;
		public bool IsEnable { get; set; }
		public bool IsStopped { get; set; }

		[global::OpenPCR.Migration("fb4f8bcd-1f76-4aec-85d3-86661a99fe86")]
		public QuestAutoProgressData()
		{
			resultDataDic = new Dictionary<int, ResultData>();
		}
	}
}
