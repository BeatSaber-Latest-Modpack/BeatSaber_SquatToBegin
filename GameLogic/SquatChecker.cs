using System;
using System.Threading.Tasks;
using SiraUtil.Tools.FPFC;
using UnityEngine;
using Zenject;

namespace SquatToBegin.GameLogic {
	class SquatChecker : ILateTickable, IDisposable {
		public static bool enableOnNextSong = false;
		static int forcedSquatsOnNextStart = 0;

		readonly AudioTimeSyncController atsc;
		readonly PauseMenuManager pauseMenuManager;

		public bool allowPlay { get; private set; } = false;

		readonly Instructor instructor;

		// Not looked up by Camera.stereoEnabled, desktop cameras (e.g. those of Camera2) can have that set too
		readonly Transform headTransform;

		public SquatChecker(
			AudioTimeSyncController atsc,
			PlayerTransforms playerTransforms,
			PauseMenuManager pauseMenuManager,
			IFPFCSettings FPFCSettings,
			Instructor instructor
		) {
#if !DEBUG
			if(FPFCSettings.Enabled) {
				allowPlay = true;
				return;
			}
#endif

			this.pauseMenuManager = pauseMenuManager;
			this.atsc = atsc;
			headTransform = playerTransforms._headTransform;

			this.instructor = instructor;

			pauseMenuManager.didPressRestartButtonEvent += PauseMenuManager_didPressRestartButtonEvent;

			if(!ShouldSquat())
				return;

			enableOnNextSong = false;
			forcedSquatsOnNextStart = 0;
		}

		public bool ShouldSquat(bool enableOverride = false) {
			if(forcedSquatsOnNextStart < 1 && ((!enableOnNextSong && !enableOverride) || Plugin.rng.NextDouble() >= Config.Instance.Chance)) {
				allowPlay = true;
				return false;
			}

			squatsNeeded = forcedSquatsOnNextStart != 0 ?
				forcedSquatsOnNextStart : Math.Max(Config.Instance.SquatsNeeded, forcedSquatsOnNextStart);

			allowPlay = false;

			return true;
		}

		public void Dispose() {
			if(pauseMenuManager != null)
				pauseMenuManager.didPressRestartButtonEvent -= PauseMenuManager_didPressRestartButtonEvent;
		}

		private void PauseMenuManager_didPressRestartButtonEvent() {
			if(!Config.Instance.EnableAfterRestart && squatsNeeded <= 0)
				return;

			enableOnNextSong = true;
			forcedSquatsOnNextStart = squatsNeeded;
		}

		int squatsNeeded = 0;

		float standingHeight = 0;
		float targetHeight = 0;

		bool isUnsquatted = true;

		Action finishCallback;
		public void SetFinishCallback(Action callback) {
			finishCallback = callback;
		}

		public void LateTick() {
			if(atsc == null)
				return;

#if !DEBUG
			if(headTransform == null)
				return;
#endif

			if(!allowPlay) {
				if(atsc.state == IAudioTimeSource.State.Playing) {
					atsc.Pause();

					instructor.Show();
					instructor.SetText(squatsNeeded);
					instructor.PlaySound();
				}
			} else if(!Config.Instance.CountSquatsDoneMidLevel) {
				return;
			}

			float p;

#if DEBUG
			if(Input.GetKeyDown(KeyCode.Space)) {
				p = -420;
			} else {
				p = 420;
			}
#else
			p = headTransform.localPosition.y;

			if(p == 0)
				return;
#endif

			if(targetHeight == 0) {
				standingHeight = p - Math.Max(0.1f, Config.Instance.SquatAmount * .25f);
				targetHeight = p - Config.Instance.SquatAmount;
			}

			if(p >= standingHeight)
				isUnsquatted = true;

			if(isUnsquatted && p < targetHeight) {
				instructor.ConfirmSquat();

				if(squatsNeeded > 0) {
					if(--squatsNeeded == 0) {
						instructor.Hide();

						void exit() {
							finishCallback?.Invoke();
							finishCallback = null;

							allowPlay = true;
							atsc.Resume();
						}
						if(Config.Instance.UnpauseDelay > 0) {
							Task.Delay((int)(Config.Instance.UnpauseDelay * 100)).ContinueWith(x => {
								exit();
							}, TaskScheduler.FromCurrentSynchronizationContext());
						} else {
							exit();
						}
					} else {
						instructor.SetText(squatsNeeded);
					}
				}

				isUnsquatted = false;
			}
		}
	}
}
