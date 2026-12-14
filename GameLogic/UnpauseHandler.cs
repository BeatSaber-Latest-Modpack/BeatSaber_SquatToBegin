using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SiraUtil.Affinity;
using Zenject;

namespace SquatToBegin.GameLogic {
	class UnpauseHandler : IAffinity {
		[Inject] readonly Instructor instructor = null;
		[Inject] readonly SquatChecker squatChecker = null;

		bool resuming;

		[AffinityPatch(typeof(PauseController), nameof(PauseController.Resume))]
		[AffinityPrefix]
		bool Prefix(PauseController __instance, PauseMenuManager ____pauseMenuManager) {
			if(resuming || !squatChecker.allowPlay)
				return true;

			instructor.SetActionText("continue");
			if(squatChecker.ShouldSquat(true)) {
				____pauseMenuManager.gameObject.SetActive(false);

				squatChecker.SetFinishCallback(() => {
					____pauseMenuManager.gameObject.SetActive(true);
					resuming = true;
					try { __instance.Resume(); } finally { resuming = false; }
				});

				return false;
			}

			return true;
		}
	}
}
