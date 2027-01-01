using global::OpenPCR.Runtime.Api;
using Elements.Battle.Core;

namespace Elements
{
	public class ExSkillScriptable : ScriptableObject
	{
		public AnimationCurve KnockAnimationCurve;
		public AnimationCurve KnockDownAnimationCurve;
		public eEffectType EffectType;
		[global::OpenPCR.Migration("99e84986-7a13-48a7-ac20-17618ce5c037")]
		public ExSkillScriptable()
		{
		}
	}
}
