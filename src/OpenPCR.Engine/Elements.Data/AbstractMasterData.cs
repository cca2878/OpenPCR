namespace Elements.Data
{
	public abstract class AbstractMasterData
	{
		[global::OpenPCR.Migration("ca1ccb7b-fb5a-4ea2-b881-5af631e81d69")]
		public AbstractMasterData(AbstractMasterDatabase db)
		{
		}

		public abstract void Unload();
	}
}
