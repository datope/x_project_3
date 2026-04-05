
public static class LicensePlateFormats
{
	[SkipHotload]
	public static readonly List<LicensePlateFormat> All =
	[
		new LicensePlateFormat
		{
			Country = "USA",
			Patterns = ["AAA-111", "AA 1111", "A111AA"],
			ForbiddenWords = ["ASS", "FCK", "SEX"],
			Regions = ["CA", "NY", "TX", "FL", "WA"]
		},
		new LicensePlateFormat
		{
			Country = "UK",
			Patterns = ["AA11 AAA", "A111 AAA"],
			ForbiddenWords = ["SEX", "FCK"],
			Regions = ["LON", "MAN", "BIR", "LIV"]
		},
		new LicensePlateFormat
		{
			Country = "Germany",
			Patterns = ["AA-1111", "A-AA 111"],
			ForbiddenWords = ["SS", "SA"],
			Regions = ["B", "M", "F", "S"]
		},
		new LicensePlateFormat
		{
			Country = "Russia",
			Patterns = ["A111AAR"],
			ForbiddenWords = [],
			Regions = ["77", "78", "99", "50"]
		},
		new LicensePlateFormat
		{
			Country = "France",
			Patterns = ["AA-111-AA", "111 AAA 11"],
			ForbiddenWords = ["SEX", "FCK"],
			Regions = ["75", "13", "69", "33"]
		},
		new LicensePlateFormat
		{
			Country = "Japan",
			Patterns = [
				"A11-11",       // Легковые: 12-34
            ],
			ForbiddenWords = [
				"アヘン", "シツ", "シン", "ヒン", "メス",
				"ニン", "ヤク", "ワイセ", "バカ", "アホ"
			],
			Regions = [
				"北海道", "青森", "岩手", "宮城", "秋田",
				"山形", "福島", "茨城", "栃木", "群馬",
				"埼玉", "千葉", "東京", "神奈川", "新潟",
				"富山", "石川", "福井", "山梨", "長野",
				"岐阜", "静岡", "愛知", "三重", "滋賀",
				"京都", "大阪", "兵庫", "奈良", "和歌山",
				"鳥取", "島根", "岡山", "広島", "山口",
				"徳島", "香川", "愛媛", "高知", "福岡",
				"佐賀", "長崎", "熊本", "大分", "宮崎",
				"鹿児島", "沖縄"
			],
			ClassSymbols = [
				"あ", "い", "う", "え", "お",
				"か", "き", "く", "け", "こ",
				"さ", "し", "す", "せ", "そ",
				"た", "ち", "つ", "て", "と",
				"な", "に", "ぬ", "ね", "の",
				"は", "ひ", "ふ", "へ", "ほ",
				"ま", "み", "む", "め", "も",
				"や", "ゆ", "よ",
				"ら", "り", "る", "れ", "ろ",
				"わ", "を", "ん"
			]
		}
	];
}
