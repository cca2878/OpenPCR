namespace Elements
{
	public class SkillLimitCounter
	{
		public int skill_id { get; private set; }

		public int counter { get; private set; }

		[global::OpenPCR.Migration("ceb7dc1a-b6a4-4e4f-a843-059b787441fd")]
		public SkillLimitCounter()
		{
			initializeSkillLimitCounter();
		}

		[global::OpenPCR.Migration("393b09d7-cdd4-47a3-9be9-d2232435904a")]
		public SkillLimitCounter(int _skillId, int _counter)
		{
			skill_id = _skillId;
			counter = _counter;
		}

		[global::OpenPCR.Migration("fb8ef657-6f13-4a0a-937f-0bf549cabf34")]
		private void initializeSkillLimitCounter()
		{
			skill_id = 0;
			counter = 0;
		}
	}
}
