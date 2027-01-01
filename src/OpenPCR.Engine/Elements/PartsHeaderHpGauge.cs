using global::OpenPCR.UICompat;
using global::OpenPCR.Runtime.Api;
using System.Collections;

namespace Elements
{
	public class PartsHeaderHpGauge : MonoBehaviour
	{
		[SerializeField]
		private UISlider lateSlider;
		[SerializeField]
		private float gaugeDuration = 0.2f;
		[SerializeField]
		private float redGaugeDuration = 0.5f;
		private float toSliderValue;
		private Transform gaugeParticleParent;
		private ParticleSystem gaugeParticle;
		public UISlider TargetSlider { get; private set; }

		private UISlider targetLateSlider;
		private Coroutine gaugeUpdateCoroutine;
		private Coroutine redGaugeUpdateCoroutine;
		[global::OpenPCR.Migration("10d2db7c-b313-4eb8-ae1f-e02e23cf4b5e")]
		public PartsHeaderHpGauge()
		{
		}


		[global::OpenPCR.Migration("173c48ee-cb53-405e-bf8c-da6874cb388b")]
		public void PlaySliderAnimation(float _toValue)
		{
			if (toSliderValue != _toValue)
			{
				toSliderValue = _toValue;
				stopGaugeUpdate();
				gaugeUpdateCoroutine = StartCoroutine(updateGauge(TargetSlider.value, toSliderValue));
			}
		}

		[global::OpenPCR.Migration("8efb1560-e3ba-46e2-adbd-756d65de92f3")]
		private IEnumerator updateGauge(float _fromValue, float _toValue)
		{
			float time = 0f;
			setGaugeParticleEnable(true);
			while (!(time > gaugeDuration))
			{
				yield return null;
				time += Time.deltaTime;
				float factor = Mathf.Clamp01(time / gaugeDuration);
				float value = _fromValue + (_toValue - _fromValue) * factor;
				TargetSlider.value = value;
				setGaugeParticlePos(value);
			}

			setGaugeParticleEnable(false);
			stopRedGaugeUpdate();
			redGaugeUpdateCoroutine = StartCoroutine(updateGaugeRed(lateSlider.value, _toValue));
			stopGaugeUpdate();
		}

		[global::OpenPCR.Migration("d5909169-7127-4183-8fdf-7f8e10ce15da")]
		private void stopGaugeUpdate()
		{
			if (gaugeUpdateCoroutine != null)
			{
				StopCoroutine(gaugeUpdateCoroutine);
				gaugeUpdateCoroutine = null;
			}
		}

		[global::OpenPCR.Migration("3ce276e7-bc1e-47ec-81aa-83248cb4859e")]
		private IEnumerator updateGaugeRed(float _fromValue, float _toValue)
		{
			while (gaugeUpdateCoroutine != null)
				yield return null;
			float time = 0f;
			while (!(time > redGaugeDuration))
			{
				yield return null;
				time += Time.deltaTime;
				float factor = Mathf.Clamp01(time / redGaugeDuration);
				targetLateSlider.value = _fromValue + (_toValue - _fromValue) * factor;
			}

			stopRedGaugeUpdate();
		}

		[global::OpenPCR.Migration("d9ff600c-707e-4ae9-8c6c-f64532786279")]
		private void stopRedGaugeUpdate()
		{
			if (redGaugeUpdateCoroutine != null)
			{
				StopCoroutine(redGaugeUpdateCoroutine);
				redGaugeUpdateCoroutine = null;
			}
		}

		[global::OpenPCR.Migration("f8116ea7-04bb-44f3-b6e8-c544300f1d7f")]
		private void setGaugeParticlePos(float _rate)
		{
			float sliderX = TargetSlider.transform.localPosition.x;
			int width = TargetSlider.foregroundWidget.width;
			Vector3 position = gaugeParticleParent.localPosition;
			float halfWidth = (float)width * 0.5f;
			float startX = sliderX - halfWidth + 8f;
			float endX = sliderX + halfWidth;
			float factor = Mathf.Clamp01(_rate);
			gaugeParticleParent.localPosition = new Vector3(startX + factor * (endX - startX), position.y, position.z);
		}

		[global::OpenPCR.Migration("8ce3dc36-3b41-4eaf-90ff-68f5dba651d6")]
		private void setGaugeParticleEnable(bool _enable)
		{
			if (_enable)
				gaugeParticle.Play(true);
			else
			{
				gaugeParticle.Clear(true);
				gaugeParticle.Stop(true);
			}
		}
	}
}
