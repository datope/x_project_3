using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox;

namespace VeloxNeo;

/// <summary>
/// Базовые/универсальные дефолты для VeloxNeo.
/// Теперь основной и более характерный тюнинг для Лады 2107 находится в Lada2107Tune.cs.
/// Этот файл оставлен как fallback и для других машин.
/// </summary>
public static class VeloxNeoTune
{
	// ========== КУЗОВ: вес машины и как она ведёт себя при вращении ==========
	public static class Chassis
	{
		/// <summary>Масса кузова (кг). Как <c>VeloXBase</c> в <c>cars</c> (2114): 900.</summary>
		public const float MassKg = 900f;
		/// <summary>Искусственное «замедление» вращения кузова. (Машина меньше дёргается и крутится как юла; это не ветер и не шины, а подкрутка стабильности.)</summary>
		public static readonly Vector3 AngularDrag = new( -0.1f, -0.1f, -3 );
		/// <summary>
		/// Тензор инерции кузова — три числа «насколько трудно крутить машину» вокруг трёх осей.
		/// (Простыми словами: не масса, а «упрямство при крене, кивке и развороте».
		/// Большое число = машину сложнее раскачать/перевернуть этим способом вращения.
		/// Здесь это стартовая настройка тела в OnStart.)
		/// </summary>
		public static readonly Vector3 BodyInertiaTensor = new( 800000, 6000000, 4000000 );
		/// <summary>Насколько скользит корпус по земле, если он касается. (Не шины — именно кузов/бампер.)</summary>
		public const float ColliderFriction = 0.3f;
	}

	// ========== ТОРМОЗА: насколько сильно колодки жмут колёса ==========
	public static class Brakes
	{
		/// <summary>Сила тормоза на передние колёса. (Больше — резче тормозит перед.)</summary>
		public const float BrakeForce = 4500f;
		/// <summary>Сила ручника на задние колёса. (Больше — сильнее блокирует зад и проще заносить.)</summary>
		public const float HandbrakeForce = 35000f;
	}

	// ========== ИНЕРЦИЯ В КАЖДОМ КАДРЕ ФИЗИКИ (ещё раз «упрямство» при поворотах) ==========
	public static class PhysInertia
	{
		/// <summary>
		/// Три числа — снова «насколько трудно крутить машину» вокруг её собственных осей, но уже в основной симуляции каждый кадр.
		/// (Умножается на массу: тяжёлая машина с теми же числами ведёт себя иначе.
		/// Больше — развороты и крен ощущаются тяжелее/медленнее.)
		/// </summary>
		public static readonly Vector3 Diagonal = new( 800, 3000, 6000 );
		/// <summary>Множитель к трём числам выше. (1 = как есть; подкрутить всё разом, не трогая сами 800/3000/6000.)</summary>
		public static readonly Vector3 Offset = new( 1, 1, 1 );
	}

	// ========== ВОЗДУХ: сопротивление и прижим ==========
	public static class Aero
	{
		/// <summary>Примерные длина/ширина/высота кузова в метрах. (Нужны игре, чтобы оценить «лоб» и «бок» для сопротивления воздуха.)</summary>
		public static readonly Vector3 Dimensions = new( 2f, 4.5f, 1.5f );
		/// <summary>Как <c>VeloXCar.Aerodinamics</c> в <c>cars</c> (2114).</summary>
		public const float FrontalCd = 0.35f;
		/// <summary>Как <c>VeloXCar.Aerodinamics</c> в <c>cars</c>.</summary>
		public const float SideCd = 1.05f;
		/// <summary>Как <c>VeloXCar.Aerodinamics</c> в <c>cars</c>.</summary>
		public const float MaxDownforceSpeed = 80f;
		/// <summary>
		/// Множитель к силе лобового сопротивления (тот же код, что <c>cars</c>, но 2108 визуально компактнее / колёса r≈0.32 — на практике вылезает ~230 vs ~180 у 2114).
		/// ~<c>(230/180)³ ≈ 2.05</c> теор. для чистого «потолка по мощности»; 1.75–1.95 — разумный диапазон подгонки.
		/// </summary>
		public const float LongitudinalDragScale = 1.88f;
	}

	// ========== ПРИЖИМ: аркадная сила, которая давит машину к дороге ==========
	public static class Downforce
	{
		public const float Strength = 0f;
		public const bool AntiRollBarEnabled = false;
		public const bool CurbAssistEnabled = false;
		public const float MaxRollDegrees = 35f;
		public const float MaxPitchDegrees = 45f;
	}

	// ========== РУЛЬ: углы поворота колёс ==========
	public static class Steering
	{
		/// <summary>Максимум, насколько можно повернуть передние колёса в градусах. (Больше — можно круче резать повороты.)</summary>
		public const float MaxSteerAngleDeg = 40f;
		/// <summary>Кастер — наклон оси поворота колеса как на велосипедной вилке. (Влияет на то, как колесо «встает» и ведёт себя в подвеске; не путать с просто углом руля.)</summary>
		public const float CasterDeg = 25f;
	}

	/// <summary>Двигатель: класс в коде называется <see cref="Engine"/>, здесь блок назван Motor, чтобы имена не бились.</summary>
	public static class Motor
	{
		/// <summary>Обороты на холостом ходу. (Минимальные обороты, когда газ отпущен и мотор работает.)</summary>
		public const float IdleRpm = 900f;
		/// <summary>Макс. мощность (кВт), как <c>Engine.MaxPower</c> по умолчанию в <c>cars</c> (120, не 1200).</summary>
		public const float MaxPowerKw = 120f;
		/// <summary>Потери внутри мотора от 0 до 1. (Больше — часть мощности «съедается» трением/насосом, меньше доходит до колёс.)</summary>
		public const float EngineLossPercent = 0.8f;
		/// <summary>Лимит оборотов — выше нельзя. (Как отсечка: дальше газ не даёт крутить сильнее.)</summary>
		public const float RevLimiterRpm = 6700f;
		/// <summary>Как долго держится отсечка. (Длиннее — более рваный звук/ощущение на лимите.)</summary>
		public const float RevLimiterCutoffDuration = 0.12f;
		/// <summary>Сколько секунд крутится стартер при запуске.</summary>
		public const float StartDuration = 0.5f;
		/// <summary>
		/// Инерция мотора в цепи «коленвал — коробка — колёса».
		/// (Простыми словами: насколько трудно в игре разогнать/затормозить вращение мотора; больше — обороты меняются плавнее, меньше — резче.)
		/// </summary>
		public const float Inertia = 0.25f;

		/// <summary>
		/// Кривая мощности: по горизонтали «где по тахометру», по вертикали «какая доля от максимума силы».
		/// (Простыми словами: на низких оборотах слабее, в середине сильнее, на красной зоне снова падает — как настоящий мотор.)
		/// </summary>
		public static Curve DefaultPowerCurve() => new( new List<Curve.Frame>
		{
			new( 0, 0.4f ),
			new( 0.16f, 0.65f ),
			new( 0.32f, 0.85f ),
			new( 0.64f, 1f ),
			new( 0.8f, 0.9f ),
			new( 0.9f, 0.6f ),
			new( 1f, 0.2f ),
		} );
	}

	/// <summary>Коробка передач: класс в коде <see cref="Transmission"/>, здесь блок Gearbox.</summary>
	public static class Gearbox
	{
		/// <summary>Числа передач «вперёд» — чем больше первое, тем короче первая (сильнее толчок с места, ниже скорость на ней).</summary>
		public static readonly float[] ForwardGearRatios = { 3.59f, 2.02f, 1.38f, 1f, 0.87f };
		/// <summary>Передача заднего хода. (Обычно одно отрицательное число.)</summary>
		public static readonly float[] ReverseGearRatios = { -4f };
		/// <summary>Главная пара (как финальный множитель ко всем передачам). (Больше — короче вся коробка: быстрее вылетают обороты, ниже макс. скорость на передаче.)</summary>
		public const float FinalGearRatio = 4.3f;
		/// <summary>При каких оборотах мотора коробка хочет переключиться вверх (ориентир для авто-логики).</summary>
		public const float UpshiftRpm = 2800f;
		/// <summary>При каких оборотах хочет переключиться вниз.</summary>
		public const float DownshiftRpm = 1400f;
		/// <summary>Пауза после переключения. (Чтобы коробка не дёргалась туда-сюда каждый кадр.)</summary>
		public const float PostShiftBan = 0.5f;
		/// <summary>Длительность самого переключения в игре.</summary>
		public const float ShiftDuration = 0.2f;
		/// <summary>Насколько сильно газ двигает момент переключения. (Если в коде включена «умная» коробка.)</summary>
		public const float VariableShiftIntensity = 0.3f;
		/// <summary>Сколько можно ехать, чтобы переключить D/N/R (порог в единицах из кода коробки).</summary>
		public const float DnrSpeedThreshold = 0.4f;
		/// <summary>Инерция вала коробки. (Та же идея: больше — плавнее набирает/сбрасывает обороты в модели.)</summary>
		public const float Inertia = 0.01f;

		public static Transmission.TransmissionGearingProfile DefaultGearingProfile()
		{
			return new Transmission.TransmissionGearingProfile
			{
				ForwardGears = new List<float>( ForwardGearRatios ),
				ReverseGears = new List<float>( ReverseGearRatios ),
			};
		}
	}

	/// <summary>Сцепление: класс <see cref="Clutch"/>, здесь Coupling.</summary>
	public static class Coupling
	{
		/// <summary>С каких оборотов авто-сцепление начинает сцепляться с коробкой.</summary>
		public const float EngagementRpm = 1200f;
		/// <summary>Насколько газ сдвигает момент сцепления. (Больше газа — раньше/агрессивнее зацеп.)</summary>
		public const float ThrottleEngagementOffsetRpm = 400f;
		/// <summary>Диапазон оборотов, за который сцепление плавно доходит от «выжато» до «отпущено».</summary>
		public const float EngagementRange = 400f;
		/// <summary>Инерция дисков сцепления. (Влияет на плавность передачи крутящего момента.)</summary>
		public const float Inertia = 0.02f;
		/// <summary>
		/// Имитация «ползучести» АКПП при почти разомкнутом сцеплении. В velox2114 <see cref="Clutch.ForwardStep"/> не вызывает ApplyCreepTorque —
		/// при низком engagement <c>outputTorqueClamp</c> обнуляет момент и с места почти не тянет.
		/// </summary>
		public const float CreepTorqueNm = 50f;
		/// <summary>Порог <see cref="VeloxNeoBase.TotalSpeed"/> (дюйм/с), ниже которого подмешивается creep.</summary>
		public const float CreepSpeedLimitInchesPerSec = 150f;
	}

	// ========== Мелкие инерции узлов, которые создаются вместе с силовым агрегатом ==========
	public static class PowertrainRuntime
	{
		/// <summary>Инерция «шестерёнки» у колеса в модели привода. (Обычно маленькое число.)</summary>
		public const float WheelPowertrainInertia = 0.01f;
		/// <summary>Инерция дифференциала. (Чуть тяжелее крутится вся ось в модели.)</summary>
		public const float DifferentialInertia = 0.1f;
	}

	// ========== Колесо: размер, пружина, шина, сцепление (позиция колеса на машине — НЕ здесь, она в сцене на объекте) ==========
	public static class Wheel
	{
		/// <summary>Радиус колеса в метрах (физика и цилиндр трасса). Подгоняй под модель; на «достать лучом до земли» влияет слабее, чем <see cref="RestLengthMeters"/>.</summary>
		public const float RadiusMeters = 0.35f;
		/// <summary>Ширина пятна контакта с землёй в метрах. (Шире — проще набирать сцепление, но это упрощённая модель.)</summary>
		public const float WidthMeters = 0.1f;
		/// <summary>Масса одного колеса вместе с подвеской «на пружине» в кг.</summary>
		public const float MassKg = 5f;
		/// <summary>
		/// Длина луча подвески в покое, **метры** — от ступицы вниз до конца трассировки. **Главный рычаг «колёса достают до земли»:**
		/// если шины висят в воздухе — **увеличивай** (например 0.22 → 0.28 → 0.35), пока в игре не появится стабильный контакт.
		/// </summary>
		public const float RestLengthMeters = 0.22f;
		/// <summary>
		/// Опускает старт луча вдоль локального Down **кузова** (метры → дюймы на колесе = <c>LengthOffset</c>), как в cars <c>VeloXWheel</c>. Длина луча только <see cref="RestLengthMeters"/>.
		/// </summary>
		public const float TraceHubDropMeters = 0f;
		/// <summary>Жёсткость пружины. (Больше — жёстче машина, сильнее отскоки.)</summary>
		public const float SpringStiffness = 20000f;
		/// <summary>Демпфер когда подвеска разжимается (отбой).</summary>
		public const float ReboundStiffness = 2200f;
		/// <summary>Демпфер когда подвеска сжимается (на кочку).</summary>
		public const float CompressionStiffness = 2400f;

		/// <summary>
		/// Инерция колеса при вращении вокруг своей оси.
		/// (Простыми словами: насколько колесо «тяжело раскрутить»; больше — медленнее набирает обороты при газе.)
		/// </summary>
		public const float InertiaOverride = 1.5f;
		/// <summary>Множитель к жёсткости пружины. (1 = как в SpringStiffness; чуть больше/меньше — подкрутить без смены большого числа.)</summary>
		public const float StiffnessOffset = 1f;
		/// <summary>Насколько дорога «липкая» для этой шины. (1 = норма, меньше — как лёд, больше — как наклейка.)</summary>
		public const float SurfaceGrip = 1f;
		/// <summary>Доп. сопротивление качению от типа покрытия.</summary>
		public const float SurfaceResistance = 0.05f;
		/// <summary>Общий множитель к силам сцепления шины. (Грубо: сильнее/слабее цепляется за асфальт.)</summary>
		public const float GripMult = 1f;
		/// <summary>На какую вертикальную нагрузку в ньютонах рассчитана шина в модели. (Влияет на кривые трения.)</summary>
		public const float LoadRating = 5400f;
		/// <summary>Сопротивление качению как маленький постоянный тормоз. (Больше — чуть сильнее тормозит сама дорога.)</summary>
		public const float RollingResistanceTorque = 48f;
		/// <summary>Потолок силы разгона/торможения вдоль дороги до «шина сдалась». (Больше — можно сильнее тянуть без пробуксовки в модели.)</summary>
		public const float PeakForwardFriction = 11000f;
		/// <summary>Потолок боковой силы (повороты, занос). (Больше — круче влезает в поворот до срыва.)</summary>
		public const float PeakSideFriction = 18000f;
	}

	// ========== Порядок колёс: кто передний левый и т.д. ==========
	public static class WheelOrder
	{
		/// <summary>
		/// Раскладывает колёса в порядок: переднее левое, переднее правое, заднее левое, заднее правое.
		/// (Смотрит на позицию колеса относительно машины: у кого X больше — тот ближе к переду, у кого Y больше — тот левее.)
		/// </summary>
		public static List<VeloxNeoWheel> SortFlFrRlRr( IEnumerable<VeloxNeoWheel> wheels )
		{
			return wheels
				.Where( w => w is not null && w.IsValid() )
				.OrderByDescending( w => w.LocalPosition.x )
				.ThenByDescending( w => w.LocalPosition.y )
				.ToList();
		}
	}
}

/// <summary>
/// Множители к уже настроенным в ассете <see cref="EngineStream"/> звукам (гудок + моторный стрим). Значения 1 = как в ресурсе; в HUD до 5 = 500%.
/// </summary>
[Serializable]
public sealed class VeloxNeoVehicleSoundTuneData
{
	/// <summary> Громкость гудка (0–5). </summary>
	public float HornVolumeMult { get; set; } = 1f;

	/// <summary> Громкость моторного стрима (0–5), к <see cref="StreamParameters.Volume"/>. </summary>
	public float EngineVolumeMult { get; set; } = 1f;

	/// <summary> Питч мотора (0.1–5), к <see cref="StreamParameters.Pitch"/>. </summary>
	public float EnginePitchMult { get; set; } = 1f;

	/// <summary> «Редлайн» у отсечки: множитель к силе и частоте дрожи (0–5). </summary>
	public float RedlineMult { get; set; } = 1f;

	/// <summary> Множитель к <see cref="StreamParameters.WobbleFrequency"/> при перегазовке после передачи. </summary>
	public float WobbleFrequencyMult { get; set; } = 1f;

	/// <summary> Множитель к <see cref="StreamParameters.WobbleStrength"/>. </summary>
	public float WobbleStrengthMult { get; set; } = 1f;

	/// <summary> Громкость слоя holostie (холостой), к кроссфейду (0–5). </summary>
	public float LayerHolostieMult { get; set; } = 1f;

	/// <summary> Громкость слоя low_rev. </summary>
	public float LayerLowRevMult { get; set; } = 1f;

	/// <summary> Громкость слоя mid_rev. </summary>
	public float LayerMidRevMult { get; set; } = 1f;

	/// <summary> Громкость слоя high_rev. </summary>
	public float LayerHighRevMult { get; set; } = 1f;
}

/// <summary> Двигатель, коробка, сцепление и аэродинамика — применяется на <see cref="VeloxNeoBase"/> / шасси. </summary>
[Serializable]
public sealed class VeloxNeoPowertrainTuneData
{
	// Engine
	[Property, Group( "Engine" )] public float MaxPowerKw { get; set; } = VeloxNeoTune.Motor.MaxPowerKw;
	[Property, Group( "Engine" )] public float RevLimiterRpm { get; set; } = VeloxNeoTune.Motor.RevLimiterRpm;
	[Property, Group( "Engine" )] public float EngineInertia { get; set; } = VeloxNeoTune.Motor.Inertia;
	[Property, Group( "Engine" )] public float EngineLossPercent { get; set; } = VeloxNeoTune.Motor.EngineLossPercent;
	[Property, Group( "Engine" )] public float IdleRpm { get; set; } = VeloxNeoTune.Motor.IdleRpm;
	[Property, Group( "Engine" ), Range( 0f, 3f )] public float LossTorqueMult { get; set; } = 1f;

	// Transmission
	[Property, Group( "Transmission" )] public Transmission.TransmissionShiftType TransmissionType { get; set; } = Transmission.TransmissionShiftType.Automatic;
	[Property, Group( "Transmission" )] public bool IsSequential { get; set; } = true;
	[Property, Group( "Transmission" )] public float FinalGearRatio { get; set; } = VeloxNeoTune.Gearbox.FinalGearRatio;
	[Property, Group( "Transmission" )] public float ShiftDuration { get; set; } = VeloxNeoTune.Gearbox.ShiftDuration;
	[Property, Group( "Transmission" )] public float UpshiftRpm { get; set; } = VeloxNeoTune.Gearbox.UpshiftRpm;
	[Property, Group( "Transmission" )] public float DownshiftRpm { get; set; } = VeloxNeoTune.Gearbox.DownshiftRpm;

	// Clutch
	[Property, Group( "Clutch" )] public float EngagementRpm { get; set; } = VeloxNeoTune.Coupling.EngagementRpm;
	[Property, Group( "Clutch" )] public float EngagementRange { get; set; } = VeloxNeoTune.Coupling.EngagementRange;
	[Property, Group( "Clutch" )] public float ThrottleEngagementOffsetRpm { get; set; } = VeloxNeoTune.Coupling.ThrottleEngagementOffsetRpm;
	[Property, Group( "Clutch" )] public float CreepTorqueNm { get; set; } = VeloxNeoTune.Coupling.CreepTorqueNm;

	// Aerodynamics
	[Property, Group( "Aerodynamics" )] public float FrontalCd { get; set; } = VeloxNeoTune.Aero.FrontalCd;
	[Property, Group( "Aerodynamics" )] public float SideCd { get; set; } = VeloxNeoTune.Aero.SideCd;
	[Property, Group( "Aerodynamics" )] public float MaxDownforceSpeed { get; set; } = VeloxNeoTune.Aero.MaxDownforceSpeed;

	public void ApplyTo( VeloxNeoBase v )
	{
		if ( v.Engine.IsValid() )
		{
			v.Engine.SetMaxPowerKw( MaxPowerKw );
			v.Engine.SetRevLimiterRpm( RevLimiterRpm );
			v.Engine.Inertia = EngineInertia;
			v.Engine.EngineLossPercent = EngineLossPercent;
			v.Engine.IdleRPM = IdleRpm;
			v.Engine.LossTorqueMult = Math.Clamp( LossTorqueMult, 0f, 3f );
		}
		if ( v.Transmission.IsValid() )
		{
			v.Transmission.TransmissionType = TransmissionType;
			v.Transmission.IsSequential = IsSequential;
			v.Transmission.AllowUpshiftGearSkipping = !IsSequential;
			v.Transmission.AllowDownshiftGearSkipping = !IsSequential;
			v.Transmission.FinalGearRatio = FinalGearRatio;
			v.Transmission.ShiftDuration = ShiftDuration;
			v.Transmission.PostShiftBan = ShiftDuration;
			v.Transmission.UpshiftRPM = UpshiftRpm;
			v.Transmission.DownshiftRPM = DownshiftRpm;
		}
		if ( v.Clutch.IsValid() )
		{
			v.Clutch.EngagementRPM = EngagementRpm;
			v.Clutch.EngagementRange = EngagementRange;
			v.Clutch.ThrottleEngagementOffsetRPM = ThrottleEngagementOffsetRpm;
			v.Clutch.CreepTorque = CreepTorqueNm;
		}
		if ( v is VeloxNeoChassis chassis )
		{
			chassis.FrontalCd = FrontalCd;
			chassis.SideCd = SideCd;
			chassis.MaxDownforceSpeed = MaxDownforceSpeed;
		}
	}
}

/// <summary>
/// Один набор настроек для одного колеса. (Позиция колеса на машине сюда не входит — только «как оно крутится и цепляется».)
/// На шасси: по умолчанию одна переменная WheelTuneAll копируется на все четыре колеса.
/// </summary>
[Serializable]
public sealed class VeloxNeoWheelTuneData
{
	/// <summary>Радиус в метрах. (Размер колеса.)</summary>
	[Property, Group( "Suspension" )] public float Radius { get; set; } = VeloxNeoTune.Wheel.RadiusMeters;
	/// <summary>Ширина контакта. (Пятно на дороге.)</summary>
	[Property, Group( "Suspension" )] public float Width { get; set; } = VeloxNeoTune.Wheel.WidthMeters;
	/// <summary>Масса колеса в кг.</summary>
	[Property] public float Mass { get; set; } = VeloxNeoTune.Wheel.MassKg;
	/// <summary>Длина луча подвески (м): **крути в первую очередь**, если колёса не цепляют землю.</summary>
	[Property, Group( "Suspension" )] public float RestLength { get; set; } = VeloxNeoTune.Wheel.RestLengthMeters;
	/// <summary>Старт луча ниже по локальному Down кузова (м → дюймы на колесе), как <c>LengthOffset</c> в cars.</summary>
	[Property, Group( "Suspension" )] public float TraceHubDropMeters { get; set; } = VeloxNeoTune.Wheel.TraceHubDropMeters;
	/// <summary>Жёсткость пружины. (Мягче/жёстче подвеска.)</summary>
	[Property, Group( "Suspension" )] public float SpringStiffness { get; set; } = VeloxNeoTune.Wheel.SpringStiffness;
	/// <summary>Отбой амортизатора. (Как гасится разжатие.)</summary>
	[Property, Group( "Suspension" )] public float ReboundStiffness { get; set; } = VeloxNeoTune.Wheel.ReboundStiffness;
	/// <summary>Сжатие амортизатора. (Как гасится наезд на кочку.)</summary>
	[Property, Group( "Suspension" )] public float CompressionStiffness { get; set; } = VeloxNeoTune.Wheel.CompressionStiffness;
	/// <summary>Инерция вращения колеса. (Тяжело/легко раскручивается.)</summary>
	[Property] public float Inertia { get; set; } = VeloxNeoTune.Wheel.InertiaOverride;
	/// <summary>Множитель жёсткости пружины. (Тонкая подстройка.)</summary>
	[Property, Range( 0.95f, 1.08f )] public float StiffnessOffset { get; set; } = VeloxNeoTune.Wheel.StiffnessOffset;

	/// <summary>Пресет шины. (Если пусто — при применении на колесо старый пресет не затираем.)</summary>
	[Property, Group( "Traction" )] public TirePreset Tire { get; set; }
	/// <summary>Липкость дороги для этой шины.</summary>
	[Property, Group( "Traction" )] public float SurfaceGrip { get; set; } = VeloxNeoTune.Wheel.SurfaceGrip;
	/// <summary>Доп. сопротивление качению.</summary>
	[Property, Group( "Traction" )] public float SurfaceResistance { get; set; } = VeloxNeoTune.Wheel.SurfaceResistance;
	/// <summary>Насколько сильно шина вцепляется в расчёте.</summary>
	[Property, Group( "Traction" )] public float GripMult { get; set; } = VeloxNeoTune.Wheel.GripMult;
	/// <summary>Номинальная нагрузка на шину (ньютоны).</summary>
	[Property, Group( "Traction" )] public float LoadRating { get; set; } = VeloxNeoTune.Wheel.LoadRating;
	/// <summary>Сопротивление качению (как маленький тормоз).</summary>
	[Property, Group( "Traction" )] public float RollingResistanceTorque { get; set; } = VeloxNeoTune.Wheel.RollingResistanceTorque;

	/// <summary>Лимит силы вперёд-назад (газ/тормоз). (Выше — сильнее можно тянуть вдоль дороги в модели.)</summary>
	[Property, Group( "Friction model" )] public float PeakForwardFriction { get; set; } = VeloxNeoTune.Wheel.PeakForwardFriction;
	/// <summary>Лимит силы вбок (поворот). (Выше — круче поворот до срыва.)</summary>
	[Property, Group( "Friction model" )] public float PeakSideFriction { get; set; } = VeloxNeoTune.Wheel.PeakSideFriction;

	/// <summary>Насколько это колесо слушается руля. (Перед обычно 1, зад обычно 0 — зад не поворачивает рулём.)</summary>
	[Property] public float SteerMultiplier { get; set; }

	public void ApplyTo( VeloxNeoWheel w, bool applySteerMultiplier = true )
	{
		if ( w is null || !w.IsValid() )
			return;

		w.Radius = Radius;
		w.Width = Width;
		w.Mass = Mass;
		w.RestLength = RestLength;
		w.LengthOffset = TraceHubDropMeters.MeterToInch();
		w.SpringStiffness = SpringStiffness;
		w.ReboundStiffness = ReboundStiffness;
		w.CompressionStiffness = CompressionStiffness;
		w.Inertia = Inertia;
		w.StiffnessOffset = StiffnessOffset;
		w.SurfaceGrip = SurfaceGrip;
		w.SurfaceResistance = SurfaceResistance;
		w.GripMult = GripMult;
		w.LoadRating = LoadRating;
		w.RollingResistanceTorque = RollingResistanceTorque;
		w.PeakForwardFriction = PeakForwardFriction;
		w.PeakSideFriction = PeakSideFriction;
		if ( applySteerMultiplier )
			w.SteerMultiplier = SteerMultiplier;

		if ( Tire is not null )
			w.Tire = Tire;
	}
}

/// <summary>
/// Настройки колёс на шасси. (Всё описано в VeloxNeoTune.cs; здесь только «когда применить» и какие пакеты взять.)
/// </summary>
public partial class VeloxNeoChassis
{
	/// <summary>Включить копирование настроек на колёса при старте. (Выключи, если хочешь крутить только на самих объектах колёс.)</summary>
	[Property, Group( "Wheels (VeloxNeoTune.cs)" )]
	public bool ApplyWheelTuneOnStart { get; set; } = true;

	/// <summary>
	/// Выкл = все четыре колеса берут настройки только из WheelTuneAll.
	/// Вкл = каждое угловое колесо берёт свой блок (FL/FR/RL/RR).
	/// </summary>
	[Property, Group( "Wheels (VeloxNeoTune.cs)" )]
	public bool WheelsUsePerCornerTune { get; set; }

	/// <summary>Один набор на все колёса, пока не включён режим по углам.</summary>
	[Property, Group( "Wheels (VeloxNeoTune.cs)" )]
	public VeloxNeoWheelTuneData WheelTuneAll { get; set; } = new();

	[Property, Group( "Wheels (VeloxNeoTune.cs)" )]
	public VeloxNeoWheelTuneData WheelTuneFL { get; set; } = new();

	[Property, Group( "Wheels (VeloxNeoTune.cs)" )]
	public VeloxNeoWheelTuneData WheelTuneFR { get; set; } = new();

	[Property, Group( "Wheels (VeloxNeoTune.cs)" )]
	public VeloxNeoWheelTuneData WheelTuneRL { get; set; } = new();

	[Property, Group( "Wheels (VeloxNeoTune.cs)" )]
	public VeloxNeoWheelTuneData WheelTuneRR { get; set; } = new();

	[Property, Group( "Powertrain (VeloxNeoTune.cs)" )]
	public VeloxNeoPowertrainTuneData PowertrainTune { get; set; } = new();

	[Property, Group( "Sound (VeloxNeoTune.cs)" )]
	public VeloxNeoVehicleSoundTuneData VehicleSoundTune { get; set; } = new();

	/// <summary>Повторно применить <see cref="WheelTuneAll"/> / per-corner к колёсам (после правок из HUD и т.п.).</summary>
	public void ApplyWheelTuneFromInspector()
	{
		if ( PowertrainTune is not null )
			PowertrainTune.ApplyTo( this );

		if ( !ApplyWheelTuneOnStart || Wheels is null || Wheels.Count == 0 )
			return;

		var ordered = VeloxNeoTune.WheelOrder.SortFlFrRlRr( Wheels );
		if ( ordered.Count != 4 )
		{
			foreach ( var w in Wheels )
				WheelTuneAll.ApplyTo( w, applySteerMultiplier: false );
			return;
		}

		if ( !WheelsUsePerCornerTune )
		{
			// Общий WheelTuneAll по умолчанию имеет SteerMultiplier=0 — не затираем углы руля с префаба (перед/зад).
			foreach ( var w in ordered )
				WheelTuneAll.ApplyTo( w, applySteerMultiplier: false );
		}
		else
		{
			WheelTuneFL.ApplyTo( ordered[0] );
			WheelTuneFR.ApplyTo( ordered[1] );
			WheelTuneRL.ApplyTo( ordered[2] );
			WheelTuneRR.ApplyTo( ordered[3] );
		}
	}
}
