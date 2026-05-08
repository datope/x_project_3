using System.Collections.Generic;
using Sandbox.Rendering;

public static class HudPainterExtensions
{
	public static Color HudColor => "#07de20";
	private static readonly Color MoneySpendColor = "#ff3b3b";
	private const string MoneyGainSoundPath = "sounds/ui/money.sound";
	private const float MoneyGainEffectSeconds = 2.25f;
	private const float MoneyGainRiseUnits = 36f;
	private static readonly Queue<(long Delta, bool PlayGainSound)> MoneyChangeQueue = new();
	private static long _activeMoneyChange;
	private static float _moneyGainStartedAt;

	public static void NotifyMoneyGain( long amount )
	{
		if ( amount <= 0 )
			return;

		NotifyMoneyDelta( amount );
	}

	public static void NotifyMoneySpent( long amount )
	{
		if ( amount <= 0 )
			return;

		NotifyMoneyDelta( -amount );
	}

	public static void NotifyMoneyDelta( long delta, bool playGainSound = true )
	{
		if ( delta == 0 )
			return;

		MoneyChangeQueue.Enqueue( (delta, playGainSound) );
	}

	private static void TryStartNextMoneyGainEffect()
	{
		if ( _activeMoneyChange != 0 || MoneyChangeQueue.Count == 0 )
			return;

		var entry = MoneyChangeQueue.Dequeue();
		_activeMoneyChange = entry.Delta;
		_moneyGainStartedAt = (float)Time.Now;
		if ( entry.PlayGainSound )
			Sound.Play( MoneyGainSoundPath );
	}

	/// <summary> Ширина панели SPEED / правого столбца HUD в «юнитах»: в коде умножается на <see cref="Hud.Scale"/>. </summary>
	public const float RightHudPanelWidthUnits = 250f;

	/// <summary> Отступ правого края столбца от края экрана (юниты × <see cref="Hud.Scale"/>), как в <c>Player.DrawSpeed</c>. </summary>
	public const float RightHudPanelRightInsetUnits = 32f;

	/// <summary> Вертикальный зазор между блоками столбца (как <c>gapHud</c> между SPEED и GEAR/RPM). </summary>
	public const float HudStackGapUnits = 4f;

	/// <summary> Высота основной панели SPEED (юниты × <see cref="Hud.Scale"/>). </summary>
	public const float SpeedMainPanelHeightUnits = 80f;

	/// <summary> Нижний край экрана строки HEALTH/MONEY (как <c>Player.DrawSpeed</c>: <c>Screen.Size.y - 32×scale</c>). </summary>
	public static float GetDefaultJobRowBottomScreenY() => Screen.Size.y - RightHudPanelRightInsetUnits * Hud.Scale;

	/// <summary> Y верхнего края панели SPEED (экранные пиксели), та же геометрия что <see cref="DrawSpeed"/>. </summary>
	public static float GetSpeedMainPanelTopScreenY( Vector2 speedHudBottomRightAnchor, float? throttle, float? brake, float extraTopGap = 0f )
	{
		float scale = Hud.Scale;
		var bottomRight = GetSpeedMainPanelBottomRight( speedHudBottomRightAnchor, throttle, brake, extraTopGap );
		return bottomRight.y - SpeedMainPanelHeightUnits * scale;
	}

	public static void DrawHudElement( this HudPainter hud, string text, Vector2 position, Texture icon = null, float iconSize = 32f, TextFlag flags = TextFlag.LeftCenter )
	{
		var textScope = new TextRendering.Scope( text, Color.White, 32 * Hud.Scale );
		textScope.TextColor = "white";
		textScope.FontName = "Poppins";
		textScope.FontWeight = 600;
		textScope.Shadow = new TextRendering.Shadow { Enabled = true, Color = "#f506", Offset = 0, Size = 2 };

		hud.SetBlendMode( BlendMode.Lighten );

		if ( icon != null )
		{
			if ( flags.HasFlag( TextFlag.Right ) )
				position.x -= iconSize * Hud.Scale;

			hud.DrawTexture( icon, new Rect( position, iconSize * Hud.Scale ), textScope.TextColor );
		}

		const float padding = 16f;

		if ( flags.HasFlag( TextFlag.Left ) )
			position.x += (iconSize + padding) * Hud.Scale;

		var rect = new Rect( position, new Vector2( 256 * Hud.Scale, iconSize * Hud.Scale ) );
		if ( flags.HasFlag( TextFlag.Right ) )
			rect.Right = rect.Left - padding * Hud.Scale;

		hud.DrawText( textScope, rect, flags );
	}

	private static void DrawBackground( this HudPainter hud, Rect rect, float cornerRadius = 8f )
	{
		var bgColor = new Color( 0f, 0f, 0f, 0.2f );
		hud.SetBlendMode( BlendMode.Normal );
		hud.DrawRect( rect, bgColor, cornerRadius * Hud.Scale );
	}

	public static void DrawHealth( this HudPainter hud, int health, Vector2 position )
	{
		float scale = Hud.Scale;
		var hudColor = HudColor;

		float panelWidth = 220f * scale;
		float panelHeight = 80f * scale;

		var panelRect = new Rect( position.x, position.y - panelHeight, panelWidth, panelHeight );

		hud.DrawBackground( panelRect );

		hud.SetBlendMode( BlendMode.Lighten );

		var labelScope = new TextRendering.Scope( "HEALTH", hudColor, 18f * scale );
		labelScope.FontName = "Poppins";
		labelScope.FontWeight = 700;

		var labelRect = new Rect( panelRect.Left + 12f * scale, panelRect.Top + 6f * scale, 80f * scale, panelHeight );
		hud.DrawText( labelScope, labelRect, TextFlag.LeftCenter );

		var valueScope = new TextRendering.Scope( health.ToString(), hudColor, 56f * scale );
		valueScope.FontName = "Poppins";
		valueScope.FontWeight = 700;

		var valueRect = new Rect( panelRect.Left + 90f * scale, panelRect.Top, 106f * scale, panelHeight );
		hud.DrawText( valueScope, valueRect, TextFlag.RightCenter );
	}

	public static void DrawSpeed( this HudPainter hud, int speed, Vector2 position, float? throttle = null, float? brake = null, float extraTopGap = 0f )
	{
		float scale = Hud.Scale;
		var hudColor = HudColor;

		float panelWidth = RightHudPanelWidthUnits * scale;
		float panelHeight = 80f * scale;
		float gapHud = 4f * scale;
		float meterH = 24f * scale;

		Vector2 currentPos = position;

		// Рисуем тормоз (теперь зеленый), если значение есть
		if ( brake.HasValue )
		{
			DrawMeter( hud, "BRAKE", brake.Value, hudColor, currentPos, panelWidth, meterH );
			currentPos.y -= (meterH + gapHud);
		}

		// Рисуем газ (зеленый), если значение есть
		if ( throttle.HasValue )
		{
			DrawMeter( hud, "GAS", throttle.Value, hudColor, currentPos, panelWidth, meterH );
			currentPos.y -= (meterH + gapHud);
		}

		// Дополнительный зазор между GAS и SPEED (например, для строки GEAR/RPM)
		currentPos.y -= extraTopGap;

		// Основная панель скорости
		var panelRect = new Rect( currentPos.x - panelWidth, currentPos.y - panelHeight, panelWidth, panelHeight );

		hud.DrawBackground( panelRect );

		hud.SetBlendMode( BlendMode.Lighten );

		var labelScope = new TextRendering.Scope( "SPEED", hudColor, 18f * scale );
		labelScope.FontName = "Poppins";
		labelScope.FontWeight = 700;

		var labelRect = new Rect( panelRect.Left + 16f * scale, panelRect.Top + 6f * scale, 80f * scale, panelHeight );
		hud.DrawText( labelScope, labelRect, TextFlag.LeftCenter );

		// Значение скорости
		var valueScope = new TextRendering.Scope( speed.ToString(), hudColor, 56f * scale );
		valueScope.FontName = "Poppins";
		valueScope.FontWeight = 700;

		// Сдвигаем цифры правее и даем больше ширины для отрисовки
		var valueRect = new Rect( panelRect.Right - 160f * scale, panelRect.Top, 100f * scale, panelHeight );
		hud.DrawText( valueScope, valueRect, TextFlag.RightCenter );

		// Подпись KM/H
		var unitScope = new TextRendering.Scope( "KM/H", hudColor.WithAlpha( 0.4f ), 14f * scale );
		unitScope.FontName = "Poppins";
		unitScope.FontWeight = 700;
		var unitRect = new Rect( panelRect.Right - 55f * scale, panelRect.Top + 10f * scale, 50f * scale, panelHeight );
		hud.DrawText( unitScope, unitRect, TextFlag.LeftCenter );
	}

	/// <summary>
	/// Bottom-right corner of the main SPEED panel (same math as <see cref="DrawSpeed"/> after GAS/BRAKE meters).
	/// Pass the same <paramref name="bottomRightAnchor"/>, <paramref name="throttle"/>, <paramref name="brake"/> and <paramref name="extraTopGap"/> as <see cref="DrawSpeed"/>.
	/// </summary>
	public static Vector2 GetSpeedMainPanelBottomRight( Vector2 bottomRightAnchor, float? throttle, float? brake, float extraTopGap = 0f )
	{
		float scale = Hud.Scale;
		float gapHud = 4f * scale;
		float meterH = 24f * scale;
		var currentPos = bottomRightAnchor;
		if ( brake.HasValue )
			currentPos.y -= meterH + gapHud;
		if ( throttle.HasValue )
			currentPos.y -= meterH + gapHud;
		currentPos.y -= extraTopGap;
		return currentPos;
	}

	/// <summary>
	/// Bottom Y of the speed HUD stack (same anchor as <see cref="DrawSpeed"/>) so the job row bottom matches
	/// <paramref name="jobPanelBottomY"/> (e.g. <c>Screen.Size.y - 24f * Hud.Scale</c> with ControlsHint / health).
	/// </summary>
	public static float GetSpeedHudBottomYAligningJobBottom( float jobPanelBottomY )
	{
		float scale = Hud.Scale;
		float panelHalfH = 40f * scale;
		float gapHud = 4f * scale;
		return jobPanelBottomY - 2f * panelHalfH - 2f * gapHud;
	}

	/// <summary>
	/// Bottom edge of the right HUD column area where the lowest BRAKE/GAS meter should end,
	/// keeping the MONEY/JOB block aligned to <paramref name="jobRowBottomY"/>.
	/// </summary>
	public static float GetRightHudColumnAnchorYForJobBottomAligned( float jobRowBottomY, float? throttle, float? brake )
	{
		return GetSpeedHudBottomYAligningJobBottom( jobRowBottomY );
	}

	/// <summary> Money + job under speed; compact rows (40× scale) aligned with SPEED value column. </summary>
	public static void DrawMoneyAndProfession( this HudPainter hud, long money, string profession, Vector2 speedHudBottomRight )
	{
		float scale = Hud.Scale;
		var hudColor = HudColor;

		float panelWidth = RightHudPanelWidthUnits * scale;
		float panelHalfH = 40f * scale;
		float gapHud = 4f * scale;
		const float moneyValueRightInsetUnits = 36f;
		const float moneySymbolRightInsetUnits = 30f;
		const float moneySymbolSizeUnits = 20f;
		const float jobValueRightInsetUnits = 48f;

		const float moneyLabelFont = 18f;
		const float jobLabelFont = 18f;
		const float professionNameFont = 18f;

		FormatMoneyHud( money, out var moneyNumber, out var valueFont );

		profession = string.IsNullOrWhiteSpace( profession ) ? "Racer" : profession.Trim();

		float yMoneyBottom = speedHudBottomRight.y + gapHud + panelHalfH;
		var moneyRect = new Rect( speedHudBottomRight.x - panelWidth, yMoneyBottom - panelHalfH, panelWidth, panelHalfH );

		hud.DrawBackground( moneyRect );

		hud.SetBlendMode( BlendMode.Lighten );

		var moneyLabelScope = new TextRendering.Scope( "MONEY", hudColor, moneyLabelFont * scale );
		moneyLabelScope.FontName = "Poppins";
		moneyLabelScope.FontWeight = 700;

		var moneyLabelRect = new Rect( moneyRect.Left + 16f * scale, moneyRect.Top + 3f * scale, 80f * scale, panelHalfH );
		hud.DrawText( moneyLabelScope, moneyLabelRect, TextFlag.LeftCenter );

		var valueScope = new TextRendering.Scope( moneyNumber, hudColor, valueFont );
		valueScope.FontName = "Poppins";
		valueScope.FontWeight = 700;

		float moneyValueLeft = moneyRect.Left + 16f * scale + 80f * scale;
		var valueRect = new Rect( moneyValueLeft, moneyRect.Top, moneyRect.Right - moneyValueLeft - moneyValueRightInsetUnits * scale, panelHalfH );
		hud.DrawText( valueScope, valueRect, TextFlag.RightCenter );

		var unitScope = new TextRendering.Scope( "$", hudColor.WithAlpha( 0.4f ), moneySymbolSizeUnits * scale );
		unitScope.FontName = "Poppins";
		unitScope.FontWeight = 700;
		var unitRect = new Rect( moneyRect.Right - moneySymbolRightInsetUnits * scale, moneyRect.Top + 2f * scale, moneySymbolSizeUnits * scale, panelHalfH );
		hud.DrawText( unitScope, unitRect, TextFlag.LeftCenter );

		DrawMoneyGainEffect( hud, moneyRect );

		float yJobBottom = yMoneyBottom + gapHud + panelHalfH;
		var jobRect = new Rect( speedHudBottomRight.x - panelWidth, yJobBottom - panelHalfH, panelWidth, panelHalfH );

		hud.DrawBackground( jobRect );

		hud.SetBlendMode( BlendMode.Lighten );

		var jobLabelScope = new TextRendering.Scope( "JOB", hudColor, jobLabelFont * scale );
		jobLabelScope.FontName = "Poppins";
		jobLabelScope.FontWeight = 700;

		var jobLabelRect = new Rect( jobRect.Left + 16f * scale, jobRect.Top + 3f * scale, 80f * scale, panelHalfH );
		hud.DrawText( jobLabelScope, jobLabelRect, TextFlag.LeftCenter );

		var profScope = new TextRendering.Scope( profession, hudColor, professionNameFont * scale );
		profScope.FontName = "Poppins";
		profScope.FontWeight = 600;

		float profLeft = jobRect.Left + 16f * scale + 80f * scale;
		var profValueRect = new Rect( profLeft, jobRect.Top, jobRect.Right - profLeft - jobValueRightInsetUnits * scale, panelHalfH );
		hud.DrawText( profScope, profValueRect, TextFlag.RightCenter );
	}

	private static void DrawMoneyGainEffect( HudPainter hud, Rect moneyRect )
	{
		if ( _activeMoneyChange == 0 )
		{
			TryStartNextMoneyGainEffect();
			return;
		}

		float scale = Hud.Scale;
		var elapsed = (float)Time.Now - _moneyGainStartedAt;
		var fraction = Math.Clamp( elapsed / MoneyGainEffectSeconds, 0f, 1f );
		if ( fraction >= 1f )
		{
			_activeMoneyChange = 0;
			TryStartNextMoneyGainEffect();
			return;
		}

		var alpha = 1f - fraction;
		var yOffset = MoneyGainRiseUnits * scale * fraction;
		var isSpend = _activeMoneyChange < 0;
		var text = isSpend ? $"-{Math.Abs( _activeMoneyChange )}$" : $"+{_activeMoneyChange}$";
		var color = isSpend ? MoneySpendColor : HudColor;
		var scope = new TextRendering.Scope( text, color.WithAlpha( alpha ), 20f * scale );
		scope.FontName = "Poppins";
		scope.FontWeight = 800;
		scope.Shadow = new TextRendering.Shadow { Enabled = true, Color = "#0008", Offset = 0, Size = 2 };

		var rect = new Rect(
			moneyRect.Left - 120f * scale,
			moneyRect.Top - yOffset,
			112f * scale,
			moneyRect.Height );
		hud.DrawText( scope, rect, TextFlag.RightCenter );
	}

	private static void FormatMoneyHud( long amount, out string numberText, out float valueFontSize )
	{
		float scale = Hud.Scale;
		if ( amount < 0 )
			amount = 0;

		string full = amount.ToString();
		if ( full.Length > 8 )
		{
			long k = amount / 1000;
			numberText = k.ToString() + "k";
		}
		else
		{
			numberText = full;
		}

		float baseSize = 28f * scale;
		int len = numberText.Length;
		float t = Math.Clamp( 1f - (len - 4) * 0.11f, 0.38f, 1f );
		valueFontSize = baseSize * t;
	}

	private static void DrawMeter( this HudPainter hud, string label, float fraction, Color color, Vector2 position, float width, float height )
	{
		float scale = Hud.Scale;
		var panelRect = new Rect( position.x - width, position.y - height, width, height );
		hud.DrawBackground( panelRect );

		// Как у SPEED / MONEY: фон рисуется в Normal, текст — в Lighten (иначе тот же зелёный выглядит иначе).
		hud.SetBlendMode( BlendMode.Lighten );

		var labelScope = new TextRendering.Scope( label, color, 11f * scale );
		labelScope.FontName = "Poppins";
		labelScope.FontWeight = 700;

		var labelRect = new Rect( panelRect.Left + 12f * scale, panelRect.Top, 60f * scale, height );
		hud.DrawText( labelScope, labelRect, TextFlag.LeftCenter );

		float barWidth = width - 85f * scale;
		float barHeight = 10f * scale;
		var barRect = new Rect( panelRect.Right - barWidth - 12f * scale, panelRect.Center.y - barHeight / 2f, barWidth, barHeight );

		// Фон полоски
		hud.DrawRect( barRect, Color.White.WithAlpha( 0.05f ), 2f * scale );

		// Заполнение
		var fillRect = new Rect( barRect.Left, barRect.Top, barRect.Width * fraction, barRect.Height );
		hud.DrawRect( fillRect, color.WithAlpha( 0.8f ), 2f * scale );
	}

	/// <summary>
	/// Returns the top Y of the SPEED panel so elements above it can be positioned correctly.
	/// </summary>
	public static float GetSpeedPanelTopY( Vector2 bottomRightAnchor, float? throttle, float? brake, float extraTopGap = 0f )
	{
		float scale = Hud.Scale;
		float gapHud = 4f * scale;
		float meterH = 24f * scale;
		float panelHeight = 80f * scale;
		float currentY = bottomRightAnchor.y;
		if ( brake.HasValue ) currentY -= meterH + gapHud;
		if ( throttle.HasValue ) currentY -= meterH + gapHud;
		currentY -= extraTopGap;
		return currentY - panelHeight;
	}

	/// <summary>
	/// Draws GEAR (left half) and RPM (right half) in a single half-height row.
	/// <paramref name="position"/> is the bottom-right anchor of the row (same convention as DrawSpeed).
	/// </summary>
	public static void DrawGearAndRpm( this HudPainter hud, string gear, int rpm, Vector2 position )
	{
		float scale = Hud.Scale;
		var hudColor = HudColor;

		float panelWidth = RightHudPanelWidthUnits * scale;
		float panelHeight = 40f * scale;
		float innerGap = 6f * scale;
		float halfW = (panelWidth - innerGap) / 2f;

		var leftRect = new Rect( position.x - panelWidth, position.y - panelHeight, halfW, panelHeight );
		var rightRect = new Rect( position.x - panelWidth + halfW + innerGap, position.y - panelHeight, halfW, panelHeight );

		hud.DrawBackground( leftRect );
		hud.DrawBackground( rightRect );

		hud.SetBlendMode( BlendMode.Lighten );

		const float labelFont = 18f;

		// GEAR — left half
		var gearLabelScope = new TextRendering.Scope( "GEAR", hudColor, labelFont * scale );
		gearLabelScope.FontName = "Poppins";
		gearLabelScope.FontWeight = 700;
		var gearLabelRect = new Rect( leftRect.Left + 12f * scale, leftRect.Top, 50f * scale, panelHeight );
		hud.DrawText( gearLabelScope, gearLabelRect, TextFlag.LeftCenter );

		var gearValueScope = new TextRendering.Scope( gear, hudColor.WithAlpha( 0.8f ), labelFont * scale );
		gearValueScope.FontName = "Poppins";
		gearValueScope.FontWeight = 700;
		float gearValueLeft = leftRect.Left + 12f * scale + 50f * scale;
		var gearValueRect = new Rect( gearValueLeft, leftRect.Top, leftRect.Right - gearValueLeft - 8f * scale, panelHeight );
		hud.DrawText( gearValueScope, gearValueRect, TextFlag.RightCenter );

		// RPM — right half
		var rpmLabelScope = new TextRendering.Scope( "RPM", hudColor, labelFont * scale );
		rpmLabelScope.FontName = "Poppins";
		rpmLabelScope.FontWeight = 700;
		var rpmLabelRect = new Rect( rightRect.Left + 12f * scale, rightRect.Top, 50f * scale, panelHeight );
		hud.DrawText( rpmLabelScope, rpmLabelRect, TextFlag.LeftCenter );

		var rpmValueScope = new TextRendering.Scope( rpm.ToString(), hudColor.WithAlpha( 0.8f ), labelFont * scale );
		rpmValueScope.FontName = "Poppins";
		rpmValueScope.FontWeight = 600;
		float rpmValueLeft = rightRect.Left + 12f * scale + 50f * scale;
		var rpmValueRect = new Rect( rpmValueLeft, rightRect.Top, rightRect.Right - rpmValueLeft - 8f * scale, panelHeight );
		hud.DrawText( rpmValueScope, rpmValueRect, TextFlag.RightCenter );
	}

	public static void DrawAmmo( this HudPainter hud, int clipAmmo, int reserveAmmo, Vector2 position, bool usesClips = true )
	{
		float scale = Hud.Scale;
		var hudColor = HudColor;

		float panelWidth = 220f * scale;
		float panelHeight = 80f * scale;
		// Как у DrawHealth: колонка значения заканчивается на panel.Right − 24×scale
		float valueRightInset = 24f * scale;
		float valueColumnW = 106f * scale;

		var panelRect = new Rect( position.x, position.y - panelHeight, panelWidth, panelHeight );

		hud.DrawBackground( panelRect );

		hud.SetBlendMode( BlendMode.Lighten );

		var labelScope = new TextRendering.Scope( "AMMO", hudColor, 18f * scale );
		labelScope.FontName = "Poppins";
		labelScope.FontWeight = 700;

		var labelRect = new Rect( panelRect.Left + 12f * scale, panelRect.Top + 6f * scale, 80f * scale, panelHeight );
		hud.DrawText( labelScope, labelRect, TextFlag.LeftCenter );

		if ( usesClips )
		{
			float valueRight = panelRect.Right - valueRightInset;
			float gap = 1f * scale;
			float reserveW = 40f * scale;

			var reserveScope = new TextRendering.Scope( reserveAmmo.ToString(), hudColor, 22f * scale );
			reserveScope.FontName = "Poppins";
			reserveScope.FontWeight = 600;

			var reserveRect = new Rect( valueRight - reserveW, panelRect.Top + 14f * scale, reserveW, panelHeight );
			hud.DrawText( reserveScope, reserveRect, TextFlag.RightCenter );

			var clipScope = new TextRendering.Scope( clipAmmo.ToString(), hudColor, 56f * scale );
			clipScope.FontName = "Poppins";
			clipScope.FontWeight = 700;

			float clipLeft = panelRect.Left + 90f * scale;
			float clipRight = reserveRect.Left - gap;
			var clipRect = new Rect( clipLeft, panelRect.Top, Math.Max( 0f, clipRight - clipLeft ), panelHeight );
			hud.DrawText( clipScope, clipRect, TextFlag.RightCenter );
		}
		else
		{
			var ammoScope = new TextRendering.Scope( reserveAmmo.ToString(), hudColor, 56f * scale );
			ammoScope.FontName = "Poppins";
			ammoScope.FontWeight = 700;

			var ammoRect = new Rect( panelRect.Right - valueRightInset - valueColumnW, panelRect.Top, valueColumnW, panelHeight );
			hud.DrawText( ammoScope, ammoRect, TextFlag.RightCenter );
		}
	}

	public static void DrawHudElementWithLabel( this HudPainter hud, string label, string value, Vector2 position, TextFlag flags = TextFlag.LeftBottom, string secondaryValue = null )
	{
		hud.SetBlendMode( BlendMode.Lighten );

		var hudColor = HudColor;
		var shadowColor = new Color( 0, 0, 0, 0.5f );

		var labelScope = new TextRendering.Scope( label, hudColor, 14 * Hud.Scale );
		labelScope.FontName = "Poppins";
		labelScope.FontWeight = 700;
		labelScope.Shadow = new TextRendering.Shadow { Enabled = true, Color = shadowColor, Offset = 1, Size = 2 };

		var valueScope = new TextRendering.Scope( value, hudColor, 48 * Hud.Scale );
		valueScope.FontName = "Poppins";
		valueScope.FontWeight = 700;
		valueScope.Shadow = new TextRendering.Shadow { Enabled = true, Color = shadowColor, Offset = 1, Size = 3 };

		float labelHeight = 18 * Hud.Scale;
		float valueHeight = 52 * Hud.Scale;
		float totalHeight = labelHeight + valueHeight;

		Vector2 labelPos;
		Vector2 valuePos;

		if ( flags.HasFlag( TextFlag.Right ) )
		{
			labelPos = position - new Vector2( 0, totalHeight );
			valuePos = position - new Vector2( 0, valueHeight );

			var labelRect = new Rect( labelPos - new Vector2( 256 * Hud.Scale, 0 ), new Vector2( 256 * Hud.Scale, labelHeight ) );
			var valueRect = new Rect( valuePos - new Vector2( 256 * Hud.Scale, 0 ), new Vector2( 256 * Hud.Scale, valueHeight ) );

			hud.DrawText( labelScope, labelRect, TextFlag.RightTop );
			hud.DrawText( valueScope, valueRect, TextFlag.RightTop );

			if ( !string.IsNullOrEmpty( secondaryValue ) )
			{
				var secondaryScope = new TextRendering.Scope( secondaryValue, hudColor.WithAlpha( 0.7f ), 24 * Hud.Scale );
				secondaryScope.FontName = "Poppins";
				secondaryScope.FontWeight = 600;
				secondaryScope.Shadow = new TextRendering.Shadow { Enabled = true, Color = shadowColor, Offset = 1, Size = 2 };

				var secondaryRect = new Rect( valuePos - new Vector2( 256 * Hud.Scale, -valueHeight * 0.4f ), new Vector2( 256 * Hud.Scale, 28 * Hud.Scale ) );
				hud.DrawText( secondaryScope, secondaryRect, TextFlag.RightTop );
			}
		}
		else
		{
			labelPos = position - new Vector2( 0, totalHeight );
			valuePos = position - new Vector2( 0, valueHeight );

			var labelRect = new Rect( labelPos, new Vector2( 256 * Hud.Scale, labelHeight ) );
			var valueRect = new Rect( valuePos, new Vector2( 256 * Hud.Scale, valueHeight ) );

			hud.DrawText( labelScope, labelRect, TextFlag.LeftTop );
			hud.DrawText( valueScope, valueRect, TextFlag.LeftTop );
		}
	}
}
