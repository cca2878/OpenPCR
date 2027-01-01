using System.Collections.Generic;

namespace Elements.Data
{
	public class TranscendDamageParameterContainer
	{
		public List<TranscendDamageCalcurateParameter> transcendDamageParameters { get; set; }

		[global::OpenPCR.Migration("a6ba266f-a81d-4bfe-bca5-263d8bb52099")]
		public TranscendDamageParameterContainer()
		{
			transcendDamageParameters = new List<TranscendDamageCalcurateParameter>();
		}

		[global::OpenPCR.Migration("dc0c260b-0151-4b96-a96d-5c01055c5711")]
		public void AddParameter(TranscendDamageParameter _parameter)
			=> throw new global::OpenPCR.OutOfBoundaryException("Connect Rank party damage enhancement");

		[global::OpenPCR.Migration("237328d0-28fd-40e8-a807-b4b8a73e1291")]
		public double CalcTranscendDamage(double _damage, double _totalDamage)
		{
			double additional = 0d;
			for (int i = 0; i < transcendDamageParameters.Count; i++)
				additional += transcendDamageParameters[i].CalcTranscendDamage(_damage, _totalDamage);
			return additional;
		}

		[global::OpenPCR.Migration("b3c8bf3c-03e9-48e8-87cf-5ba31e16fce4")]
		public void Reset() => transcendDamageParameters.Clear();
	}
}
