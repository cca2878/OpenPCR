using global::OpenPCR.UICompat;
using global::OpenPCR.Runtime.Api;
using global::OpenPCR.Foundation;
using System;
using System.Collections.Generic;

namespace OpenPCR.UICompat
{

	public class UIGrid : UIWidgetContainer
	{

		public float cellWidth = 200f;
		public float cellHeight = 200f;

		[global::OpenPCR.Migration("c5f166a5-e222-44d8-922a-fbcb2e7c9876")]
		public UIGrid()
		{
		}

		[global::OpenPCR.Migration("a7bc2f40-2591-47b4-875c-9cc5aba899c2")]
		public virtual void Reposition()
		{
			global::OpenPCR.Presentation.Noop();
		}
	}

}
