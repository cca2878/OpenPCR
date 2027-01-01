using global::OpenPCR.Runtime.Api;

namespace Elements
{
	[global::System.Serializable]
	public class PartsHeaderRewardTween : MonoBehaviour
	{
		private int currentNum;
		private eSE updateNumSe = eSE.NONE;



		[global::OpenPCR.Migration("30591f2b-7065-4742-a85e-ae3825613034")]
		public void SetNum(int _num)
		{
			if (currentNum != _num)
			{
				currentNum = _num;
				setActiveTweenAlpha(true);
				setNumLabel(_num);
			}
		}

		[global::OpenPCR.Migration("4d4ba517-e3ec-4998-b990-10296b5a51ab")]
		private void setActiveTweenAlpha(bool _isActive)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.PartsHeaderRewardTween::setActiveTweenAlpha: reward UI widget activation backend");
		}

		[global::OpenPCR.Migration("ed766810-e7fd-453e-ac7c-af00b8f4d5aa")]
		private void setNumLabel(int _num)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.PartsHeaderRewardTween::setNumLabel: reward UI text, sound and alpha/scale tween backend");
		}
	}
}
