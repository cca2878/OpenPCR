using global::OpenPCR.UICompat;
using global::OpenPCR.Runtime.Api;
using System;
using global::OpenPCR.Foundation;

namespace Elements
{
	public class CustomUILabel : UILabel
	{
		[global::OpenPCR.Runtime.Api.SerializeField]
		private string strTextId = eTextId.NONE.ToString();
		private eTextId curTextId = eTextId.NONE;
		private Color originalColor = Color.white;
		private Color originalEffectColor = Color.white;
		private bool isUseColorCode = true;



		[global::OpenPCR.Migration("364354a6-0942-471c-b673-29055a49e5dc")]
		public void SetText(eTextId textId, params object[] args)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.CustomUILabel::SetText(Elements.eTextId, params object[])");
		}

		[global::OpenPCR.Migration("a4ff9f53-35c5-4259-8ccf-1ac444073050")]
		public void SetText(string _str, params object[] _args)
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.CustomUILabel::SetText(string, params object[])");
		}

		[global::OpenPCR.Migration("f3f3df0c-6ea2-4d02-947a-0d8ea6743454")]
		public void SetTextNum(int _num)
		{
			SetText(_num.ToString(), Array.Empty<object>());
		}
	}
}
