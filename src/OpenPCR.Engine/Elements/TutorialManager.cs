using Common;
using global::OpenPCR.Foundation;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Elements.Data;
using global::OpenPCR.Runtime.Api;

namespace Elements
{
	public class TutorialManager : ManagerSingleton<TutorialManager>
	{

		private static TutorialDefine.eTutorial currentTutorial;

		public static bool IsActive
		{
			[global::OpenPCR.Migration("cc9e6ab2-b37c-45f3-b8be-30d633866485")]
			get
			{
				if (ManagerSingleton<TutorialManager>.Instance == null) return false;
				if (!ManagerSingleton<TutorialManager>.Instance.gameObject.activeSelf) return false;
				return currentTutorial != TutorialDefine.eTutorial.NONE;
			}
		}

		[global::OpenPCR.Migration("c96a98a4-0ec6-4336-94f9-403e5a9e410b")]
		private static bool isTutorialExec(TutorialDefine.eTutorial _tutorialId)
		{
			if (ManagerSingleton<TutorialManager>.Instance == null) return false;
			if (!ManagerSingleton<TutorialManager>.Instance.gameObject.activeSelf) return false;
			return currentTutorial == _tutorialId;
		}

		[global::OpenPCR.ImplicitMigration("4c013a5f-aca9-4719-9d75-c47ffbd8764b")]
		public static bool IsStartTutorial => isTutorialExec(TutorialDefine.eTutorial.GAME_START);

		[global::OpenPCR.Migration("e172588f-51a9-4055-8afa-eefe51e0e594")]
		public TutorialManager()
		{
			throw new global::OpenPCR.OutOfBoundaryException("Elements.TutorialManager::.ctor() (tutorial bootstrap)");
		}
		[global::OpenPCR.Migration("96684174-be60-4257-b8bb-bc2ae7de6edd")]
		protected override void onInit() => throw new global::OpenPCR.OutOfBoundaryException("Elements.TutorialManager::onInit():System.Void (tutorial bootstrap)");

	}
}
