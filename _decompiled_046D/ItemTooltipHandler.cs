using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;

public class ItemTooltipHandler : EmptyActionHandler
{
	public static ItemTooltipHandler current;

	[SerializeField]
	public KeyCode key;

	[SerializeField]
	public Vector2 tooltipTranslation = new Vector3(32f, 0f);

	public const int BASE_TOOLTIP_CHAR_WIDTH = 60;

	public const float MACHINE_TOOLTIP_WIDTH_MULT = 1.2f;

	private bool advanced;

	private TooltipListener currentTooltipListener;

	private const double HOLD_MIN_BUILD_MS = 1.0;

	private const float HOLD_BUILD_TIME_FACTOR = 20f;

	private const float HOLD_MAX_SECONDS = 0.25f;

	private RichText heldTooltip;

	private TooltipListener heldListener;

	private bool heldAdvanced;

	private float heldUntil;

	private int noHoldUntilFrame = -1;

	private readonly Stopwatch buildWatch = new Stopwatch();

	public override List<KeyCode> keyListeners => new KeyCode[1] { key }.ToList();

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private void Awake()
	{
		current = this;
	}

	protected override void OnEventPress(ISet<KeyCode> keysPressed)
	{
		base.OnEventPress(keysPressed);
		advanced = true;
	}

	protected override void OnEventRelease(ISet<KeyCode> keysReleased)
	{
		base.OnEventRelease(keysReleased);
		advanced = false;
	}

	protected override bool OnEventUpdate()
	{
		if (PlayerStore.Instance.cinematicMode)
		{
			return false;
		}
		TooltipListener tooltipListener = RenderHandler.RaycastElement<TooltipListener>(Input.mousePosition);
		if (tooltipListener != null && !tooltipListener.HasTooltip())
		{
			tooltipListener = null;
		}
		if (tooltipListener != null && !UIDragHandler.isDraggingAnyUI)
		{
			int maxCharWidth = 60;
			if (tooltipListener is GameItem gameItem && gameItem.IsTag("FEED_DISPENSER_TAG"))
			{
				maxCharWidth = 90;
			}
			else if (tooltipListener is GameItem gameItem2 && gameItem2.IsGameItemType("MACHINE"))
			{
				maxCharWidth = 72;
			}
			else if (tooltipListener is GameItem gameItem3 && gameItem3.IsTag("MACHINE_MANUAL_TAG"))
			{
				maxCharWidth = 120;
			}
			OverlayHandler.current.ShowTooltip(Input.mousePosition, tooltipTranslation, BuildOrReuseTooltip(tooltipListener), maxCharWidth);
		}
		else
		{
			heldTooltip = null;
			heldListener = null;
			OverlayHandler.current.HideTooltip();
		}
		currentTooltipListener = tooltipListener;
		return base.OnEventUpdate();
	}

	protected override void OnEventReset()
	{
		if (currentTooltipListener != null)
		{
			OverlayHandler.current.HideTooltip();
		}
		currentTooltipListener = null;
		heldTooltip = null;
		heldListener = null;
	}

	private RichText BuildOrReuseTooltip(TooltipListener listener)
	{
		if (Input.anyKeyDown || Input.GetMouseButtonUp(0) || Input.GetMouseButtonUp(1) || Input.mouseScrollDelta.y != 0f)
		{
			noHoldUntilFrame = Time.frameCount + 1;
		}
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		if (heldTooltip != null && heldListener == listener && heldAdvanced == advanced && realtimeSinceStartup < heldUntil && Time.frameCount > noHoldUntilFrame)
		{
			return heldTooltip;
		}
		buildWatch.Restart();
		RichText richText = (advanced ? listener.GetTooltipAdvanced() : listener.GetTooltip());
		buildWatch.Stop();
		double totalMilliseconds = buildWatch.Elapsed.TotalMilliseconds;
		if (richText != null && totalMilliseconds >= 1.0)
		{
			heldTooltip = richText;
			heldListener = listener;
			heldAdvanced = advanced;
			heldUntil = realtimeSinceStartup + Mathf.Min((float)(totalMilliseconds / 1000.0) * 20f, 0.25f);
		}
		else
		{
			heldTooltip = null;
			heldListener = null;
		}
		return richText;
	}
}
