namespace Elements.Data
{
	public class ExtraEnhanceParameterContainer
	{
		public TeamEnhanceParameter TeamEnhanceParameter { get; private set; }
		public ContentEnhanceParameter ContentEnhanceParameter { get; private set; }

		[global::OpenPCR.Migration("0c52c977-05f4-436b-ae2f-3db46030a941")]
		public ExtraEnhanceParameterContainer(TeamEnhanceParameter _teamEnhanceParameter, ContentEnhanceParameter _contentEnhanceParameter = null)
		{
			TeamEnhanceParameter = _teamEnhanceParameter;
			ContentEnhanceParameter = _contentEnhanceParameter;
		}
	}
}
