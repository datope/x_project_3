namespace VeloX;

public enum WaterState
{
	NotOnWater,          // 0: Не на воде  
	PartialContact,      // 1: Хотя бы одна точка плавучести на воде  
	HalfSubmerged,       // 2: Хотя бы половина точек плавучести на воде  
	FullySubmerged       // 3: Полностью погружён  
}
