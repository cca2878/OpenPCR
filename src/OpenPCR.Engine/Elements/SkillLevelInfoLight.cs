using System;
using System.Collections.Generic;

namespace Elements
{
	public class SkillLevelInfoLight
	{
		public global::System.Int32 SkillLevel { get; private set; }

		[global::OpenPCR.Migration("ab210104-04aa-4d00-936b-42802fe92270")]
		public SkillLevelInfoLight()
		{
			initializeSkillLevelInfoLight();
		}

		[global::OpenPCR.Migration("27d795ee-f2b4-4572-ac84-612b5e6f8433")]
		private void initializeSkillLevelInfoLight()
		{
			SkillLevel = 0;
		}
	}
}
