namespace OpenPCR.Runtime.Api.Serialization
{
	public class FormerlySerializedAsAttribute : global::System.Attribute
	{
		private string m_oldName;

		[global::OpenPCR.Migration("1e0c40c5-40fe-4354-9df5-caedab662848")]
		public FormerlySerializedAsAttribute(string oldName)
		{
			m_oldName = oldName;
		}
	}
}
