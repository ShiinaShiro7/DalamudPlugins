using System;
using System.Collections.Immutable;
using System.Numerics;
using System.Runtime.InteropServices;

namespace ShiroAutoTreasureMaps.Core.Gather;

internal static class MapGatherTable
{
	private const uint MinerClassJobId = 16u;

	private const uint BotanistClassJobId = 17u;

	private const ushort CollectableOnlyBaseId = 1019;

	private static readonly MapGatherGroup[] groups = new MapGatherGroup[11]
	{
		new MapGatherGroup(100, ImmutableCollectionsMarshal.AsImmutableArray(new uint[1] { 46185u }), new MapGatherArea(1019, 1192, 214, new Vector3(707.7f, 25f, -167.2f), 133, ImmutableCollectionsMarshal.AsImmutableArray(new uint[3] { 34973u, 34974u, 34975u }), ImmutableCollectionsMarshal.AsImmutableArray(new Vector3[3]
		{
			new Vector3(575.1f, 28.7f, -151.2f),
			new Vector3(799.8f, 17.9f, -100.9f),
			new Vector3(748.2f, 28.4f, -249.5f)
		})), new MapGatherArea(1004, 1192, 215, new Vector3(-225.6f, 37.4f, -180f), 138, ImmutableCollectionsMarshal.AsImmutableArray(new uint[6] { 34929u, 34930u, 34931u, 34932u, 34933u, 34934u }), ImmutableCollectionsMarshal.AsImmutableArray(new Vector3[11]
		{
			new Vector3(-155.7f, 38.9f, -242.1f),
			new Vector3(-138.8f, 38.6f, -254f),
			new Vector3(-140.5f, 38.6f, -237.2f),
			new Vector3(-145f, 38.6f, -232f),
			new Vector3(-165.7f, 38.7f, -81.6f),
			new Vector3(-161.9f, 38.4f, -99.6f),
			new Vector3(-174.6f, 38.6f, -72.3f),
			new Vector3(-354.8f, 34.6f, -195.4f),
			new Vector3(-326.9f, 36f, -157.7f),
			new Vector3(-363.4f, 34.9f, -193.9f),
			new Vector3(-354.8f, 35.1f, -213.6f)
		}))),
		new MapGatherGroup(100, ImmutableCollectionsMarshal.AsImmutableArray(new uint[2] { 43556u, 43557u }), new MapGatherArea(983, 1191, 212, new Vector3(-294.6f, 28f, 59.4f), 137, ImmutableCollectionsMarshal.AsImmutableArray(new uint[6] { 34803u, 34804u, 34805u, 34806u, 34807u, 34808u }), ImmutableCollectionsMarshal.AsImmutableArray(new Vector3[12]
		{
			new Vector3(-347.9f, 21f, 182.6f),
			new Vector3(-333.1f, 21.9f, 182.5f),
			new Vector3(-342.1f, 21.5f, 182.3f),
			new Vector3(-354.8f, 20.1f, 183.2f),
			new Vector3(-336f, 30.1f, -21.5f),
			new Vector3(-344.1f, 29.9f, -16.6f),
			new Vector3(-338.1f, 29.5f, -16.7f),
			new Vector3(-335.2f, 30.2f, -25.8f),
			new Vector3(-198.6f, 32.8f, 18.5f),
			new Vector3(-189f, 32.1f, 20.8f),
			new Vector3(-210.1f, 33.8f, 10.1f),
			new Vector3(-205.8f, 33.5f, 12.8f)
		})), new MapGatherArea(991, 1191, 210, new Vector3(551.3f, 132.5f, 317.9f), 138, ImmutableCollectionsMarshal.AsImmutableArray(new uint[6] { 34851u, 34852u, 34853u, 34854u, 34855u, 34856u }), ImmutableCollectionsMarshal.AsImmutableArray(new Vector3[6]
		{
			new Vector3(575.9f, 109.8f, 440f),
			new Vector3(615.4f, 115.5f, 414.9f),
			new Vector3(477.2f, 146.1f, 278.4f),
			new Vector3(429.9f, 146.1f, 251.2f),
			new Vector3(576.4f, 137.3f, 256.1f),
			new Vector3(632.8f, 140f, 266.8f)
		}))),
		new MapGatherGroup(90, ImmutableCollectionsMarshal.AsImmutableArray(new uint[1] { 39591u }), new MapGatherArea(824, 961, 178, new Vector3(-375.1f, 140.2f, -160.8f), 108, ImmutableCollectionsMarshal.AsImmutableArray(new uint[6] { 33942u, 33943u, 33944u, 33945u, 33946u, 33947u }), ImmutableCollectionsMarshal.AsImmutableArray(new Vector3[12]
		{
			new Vector3(-291.2f, 136.4f, -228.9f),
			new Vector3(-305f, 136.2f, -229.2f),
			new Vector3(-343.5f, 140f, -243.3f),
			new Vector3(-337.4f, 136.4f, -237.7f),
			new Vector3(-477.2f, 137.2f, -150.1f),
			new Vector3(-457.2f, 136.2f, -153.3f),
			new Vector3(-472.7f, 137f, -153f),
			new Vector3(-478.1f, 136.5f, -144.8f),
			new Vector3(-335.5f, 148.5f, -83.3f),
			new Vector3(-333.5f, 148.6f, -78.4f),
			new Vector3(-327.4f, 143.6f, -118.4f),
			new Vector3(-342.3f, 145.4f, -109.3f)
		})), new MapGatherArea(846, 961, 176, new Vector3(-36.5f, -1.3f, 114.5f), 110, ImmutableCollectionsMarshal.AsImmutableArray(new uint[6] { 34018u, 34019u, 34020u, 34021u, 34022u, 34023u }), ImmutableCollectionsMarshal.AsImmutableArray(new Vector3[9]
		{
			new Vector3(-41.9f, -0.7f, 173.7f),
			new Vector3(-13.5f, 4.6f, 208.5f),
			new Vector3(-65.7f, -2.7f, 196f),
			new Vector3(44.8f, 7.2f, 98.6f),
			new Vector3(46.7f, 7.9f, 88.8f),
			new Vector3(34.4f, 3.9f, 67.1f),
			new Vector3(-124.9f, -11.3f, 89.8f),
			new Vector3(-91.3f, -8.5f, 69.1f),
			new Vector3(-117.4f, -11.7f, 38.5f)
		}))),
		new MapGatherGroup(90, ImmutableCollectionsMarshal.AsImmutableArray(new uint[2] { 36611u, 36612u }), new MapGatherArea(825, 960, 180, new Vector3(-148.4f, 278.3f, -455.6f), 108, ImmutableCollectionsMarshal.AsImmutableArray(new uint[6] { 33948u, 33949u, 33950u, 33951u, 33952u, 33953u }), ImmutableCollectionsMarshal.AsImmutableArray(new Vector3[12]
		{
			new Vector3(-213.9f, 271.5f, -456.9f),
			new Vector3(-204f, 276f, -476.6f),
			new Vector3(-209.7f, 273.1f, -467.6f),
			new Vector3(-189.2f, 282.7f, -481.8f),
			new Vector3(-175.9f, 274.3f, -357.6f),
			new Vector3(-168.4f, 275.1f, -353.1f),
			new Vector3(-153.5f, 288.5f, -371.9f),
			new Vector3(-142.8f, 289.2f, -362.8f),
			new Vector3(-79.5f, 276.6f, -527.4f),
			new Vector3(-73.2f, 277.3f, -533.9f),
			new Vector3(-83.8f, 277.6f, -541f),
			new Vector3(-87.1f, 277.6f, -536.8f)
		})), new MapGatherArea(848, 960, 179, new Vector3(-362.3f, 87.1f, 357.6f), 90, ImmutableCollectionsMarshal.AsImmutableArray(new uint[6] { 34030u, 34031u, 34032u, 34033u, 34034u, 34035u }), ImmutableCollectionsMarshal.AsImmutableArray(new Vector3[9]
		{
			new Vector3(-344.3f, 85.4f, 268.6f),
			new Vector3(-352.9f, 86.2f, 280f),
			new Vector3(-362.5f, 85.1f, 273.8f),
			new Vector3(-328.5f, 86.5f, 416.9f),
			new Vector3(-318.3f, 85.8f, 419.2f),
			new Vector3(-331.3f, 86.9f, 409.9f),
			new Vector3(-402.4f, 89.1f, 376.4f),
			new Vector3(-393f, 88.9f, 386.3f),
			new Vector3(-427.3f, 90.3f, 387f)
		}))),
		new MapGatherGroup(80, ImmutableCollectionsMarshal.AsImmutableArray(new uint[2] { 26744u, 26745u }), new MapGatherArea(596, 817, 142, new Vector3(209.6f, 4.9f, 380.3f), 124, ImmutableCollectionsMarshal.AsImmutableArray(new uint[6] { 32650u, 32651u, 32652u, 32653u, 32654u, 32655u }), ImmutableCollectionsMarshal.AsImmutableArray(new Vector3[9]
		{
			new Vector3(124f, -5.5f, 335f),
			new Vector3(114.7f, -0.2f, 324.1f),
			new Vector3(113.7f, 1.3f, 317.8f),
			new Vector3(324.5f, 27.8f, 331.2f),
			new Vector3(316.3f, 27.2f, 337.7f),
			new Vector3(308.9f, 26.3f, 346.5f),
			new Vector3(196.3f, -10.3f, 481f),
			new Vector3(203.1f, -9f, 468.1f),
			new Vector3(184.9f, -13.8f, 481.3f)
		})), new MapGatherArea(625, 814, 139, new Vector3(-396.2f, 371.7f, -357.4f), 104, ImmutableCollectionsMarshal.AsImmutableArray(new uint[6] { 32759u, 32760u, 32761u, 32762u, 32763u, 32764u }), ImmutableCollectionsMarshal.AsImmutableArray(new Vector3[12]
		{
			new Vector3(-410.7f, 362f, -272.5f),
			new Vector3(-433.5f, 364.3f, -297.1f),
			new Vector3(-434.9f, 362.8f, -279.6f),
			new Vector3(-415.8f, 361.7f, -271.8f),
			new Vector3(-454.5f, 375.3f, -407.9f),
			new Vector3(-477.6f, 379.6f, -423.1f),
			new Vector3(-461.3f, 375.4f, -405.4f),
			new Vector3(-452.2f, 374.2f, -400.4f),
			new Vector3(-301.1f, 377.6f, -390.8f),
			new Vector3(-312f, 374.5f, -372.9f),
			new Vector3(-302.4f, 376.9f, -386.2f),
			new Vector3(-298.7f, 376.5f, -381.3f)
		}))),
		new MapGatherGroup(70, ImmutableCollectionsMarshal.AsImmutableArray(new uint[2] { 17835u, 17836u }), new MapGatherArea(493, 621, 102, new Vector3(-499.8f, 15.8f, -244.5f), 120, ImmutableCollectionsMarshal.AsImmutableArray(new uint[6] { 32166u, 32167u, 32168u, 32169u, 32170u, 32171u }), ImmutableCollectionsMarshal.AsImmutableArray(new Vector3[12]
		{
			new Vector3(-578.1f, 20.1f, -153.2f),
			new Vector3(-569.7f, 17.3f, -149f),
			new Vector3(-575.4f, 18.6f, -160.2f),
			new Vector3(-569.4f, 16f, -170.2f),
			new Vector3(-404.1f, 14f, -270.8f),
			new Vector3(-394.3f, 13.4f, -275.8f),
			new Vector3(-393.6f, 13.9f, -262.4f),
			new Vector3(-406.1f, 12.2f, -255.3f),
			new Vector3(-542.4f, 15.6f, -299.6f),
			new Vector3(-516.5f, 21.8f, -346.2f),
			new Vector3(-507.7f, 9.2f, -287f),
			new Vector3(-540.3f, 17f, -304f)
		})), new MapGatherArea(517, 614, 108, new Vector3(43f, 55.8f, -473.6f), 141, ImmutableCollectionsMarshal.AsImmutableArray(new uint[6] { 32255u, 32256u, 32257u, 32258u, 32259u, 32260u }), ImmutableCollectionsMarshal.AsImmutableArray(new Vector3[11]
		{
			new Vector3(35.4f, 44.9f, -552.7f),
			new Vector3(26.5f, 49.2f, -573.2f),
			new Vector3(28.6f, 44.6f, -539f),
			new Vector3(16.8f, 45.6f, -519.9f),
			new Vector3(114.8f, 51.6f, -469.1f),
			new Vector3(100.1f, 48.4f, -481.8f),
			new Vector3(97.5f, 42.5f, -502.8f),
			new Vector3(117f, 50.6f, -478.8f),
			new Vector3(-32.3f, 80.1f, -353.9f),
			new Vector3(1.8f, 78.3f, -373.2f),
			new Vector3(-32.7f, 77.7f, -365.6f)
		}))),
		new MapGatherGroup(60, ImmutableCollectionsMarshal.AsImmutableArray(new uint[2] { 12242u, 12243u }), new MapGatherArea(352, 398, 77, new Vector3(-192.5f, -56.1f, 309f), 132, ImmutableCollectionsMarshal.AsImmutableArray(new uint[6] { 31346u, 31347u, 31348u, 31349u, 31350u, 31351u }), ImmutableCollectionsMarshal.AsImmutableArray(new Vector3[12]
		{
			new Vector3(-154.3f, -70.6f, 399.5f),
			new Vector3(-167.8f, -70.1f, 418.8f),
			new Vector3(-153f, -68.5f, 365f),
			new Vector3(-189.7f, -68.2f, 377.7f),
			new Vector3(-312f, -53.6f, 326.8f),
			new Vector3(-299.3f, -46.3f, 293.9f),
			new Vector3(-296.8f, -52f, 310.6f),
			new Vector3(-312.3f, -54.8f, 331.1f),
			new Vector3(-115.5f, -44.9f, 211.8f),
			new Vector3(-81.5f, -52.4f, 241.2f),
			new Vector3(-94.5f, -46.7f, 219.5f),
			new Vector3(-133.4f, -45.5f, 211.6f)
		})), new MapGatherArea(391, 400, 78, new Vector3(500f, 23f, 462.3f), 116, ImmutableCollectionsMarshal.AsImmutableArray(new uint[6] { 31694u, 31695u, 31696u, 31697u, 31698u, 31699u }), ImmutableCollectionsMarshal.AsImmutableArray(new Vector3[6]
		{
			new Vector3(477.1f, 24.5f, 523.1f),
			new Vector3(479.1f, 23.4f, 550.9f),
			new Vector3(594.2f, 21.5f, 493.1f),
			new Vector3(574.4f, 23.3f, 461.4f),
			new Vector3(450.9f, 19.9f, 357f),
			new Vector3(424.3f, 25.2f, 388.3f)
		}))),
		new MapGatherGroup(55, ImmutableCollectionsMarshal.AsImmutableArray(new uint[1] { 12241u }), new MapGatherArea(286, 398, 76, new Vector3(391.6f, -33.7f, -370.7f), 148, ImmutableCollectionsMarshal.AsImmutableArray(new uint[6] { 31322u, 31323u, 31324u, 31325u, 31326u, 31327u }), ImmutableCollectionsMarshal.AsImmutableArray(new Vector3[12]
		{
			new Vector3(306.3f, -29.3f, -436.5f),
			new Vector3(295.7f, -28.3f, -437f),
			new Vector3(320.9f, -28.8f, -454.5f),
			new Vector3(317.2f, -29.1f, -440.5f),
			new Vector3(336.5f, -41.8f, -244.4f),
			new Vector3(365.9f, -40.3f, -238.3f),
			new Vector3(370.4f, -40.2f, -226.9f),
			new Vector3(351.6f, -40.3f, -251.4f),
			new Vector3(501.4f, -31.5f, -433.6f),
			new Vector3(512.1f, -32.5f, -418.6f),
			new Vector3(501.1f, -32.6f, -422.4f),
			new Vector3(520.5f, -29.7f, -443.9f)
		})), new MapGatherArea(297, 398, 76, new Vector3(751.7f, -42.2f, -151.2f), 143, ImmutableCollectionsMarshal.AsImmutableArray(new uint[6] { 31388u, 31389u, 31390u, 31391u, 31392u, 31393u }), ImmutableCollectionsMarshal.AsImmutableArray(new Vector3[12]
		{
			new Vector3(748.9f, -35.3f, -236.3f),
			new Vector3(759.7f, -34.9f, -230.1f),
			new Vector3(740.1f, -35f, -248.4f),
			new Vector3(735.6f, -29.9f, -293.7f),
			new Vector3(823.5f, -38.3f, -87.1f),
			new Vector3(818.8f, -39.4f, -72.2f),
			new Vector3(814.8f, -38.2f, -99.5f),
			new Vector3(803.6f, -38.3f, -124.2f),
			new Vector3(673.7f, -50.5f, -113.3f),
			new Vector3(713.3f, -56.6f, -119.5f),
			new Vector3(691.2f, -54.6f, -107.6f),
			new Vector3(696.8f, -55.8f, -83.1f)
		}))),
		new MapGatherGroup(50, ImmutableCollectionsMarshal.AsImmutableArray(new uint[3] { 6690u, 6691u, 6692u }), new MapGatherArea(210, 138, 13, new Vector3(702.1f, 31.2f, 401.8f), 60, ImmutableCollectionsMarshal.AsImmutableArray(new uint[4] { 30548u, 30549u, 30550u, 30551u }), ImmutableCollectionsMarshal.AsImmutableArray(new Vector3[12]
		{
			new Vector3(736f, 44.3f, 356.3f),
			new Vector3(704.6f, 43.4f, 346.9f),
			new Vector3(725.1f, 45.5f, 345.9f),
			new Vector3(731.9f, 25.8f, 446f),
			new Vector3(740f, 29.3f, 437.8f),
			new Vector3(749.5f, 37.2f, 424.5f),
			new Vector3(691f, 17.1f, 439f),
			new Vector3(697.4f, 16.8f, 441.2f),
			new Vector3(643.1f, 19.7f, 415.8f),
			new Vector3(658f, 28.6f, 395.7f),
			new Vector3(673.5f, 30.9f, 394.1f),
			new Vector3(675f, 36.2f, 378.4f)
		})), new MapGatherArea(149, 146, 20, new Vector3(-380.8f, 8.7f, 511.2f), 62, ImmutableCollectionsMarshal.AsImmutableArray(new uint[4] { 30393u, 30394u, 30395u, 30396u }), ImmutableCollectionsMarshal.AsImmutableArray(new Vector3[12]
		{
			new Vector3(-329.8f, 8.7f, 486.1f),
			new Vector3(-327.7f, 12.2f, 494.1f),
			new Vector3(-331.2f, 9.5f, 472.9f),
			new Vector3(-426.4f, 8.5f, 494.6f),
			new Vector3(-409.1f, 8.1f, 493.9f),
			new Vector3(-409.1f, 8.5f, 491.9f),
			new Vector3(-410.1f, 6.7f, 554.5f),
			new Vector3(-411.9f, 7.4f, 546.9f),
			new Vector3(-412.8f, 7.7f, 517.2f),
			new Vector3(-370.9f, 9f, 534.8f),
			new Vector3(-373.4f, 9.1f, 530f),
			new Vector3(-357.5f, 9f, 516.9f)
		}))),
		new MapGatherGroup(45, ImmutableCollectionsMarshal.AsImmutableArray(new uint[1] { 6689u }), new MapGatherArea(186, 139, 15, new Vector3(439f, -0.3f, 190.8f), 52, ImmutableCollectionsMarshal.AsImmutableArray(new uint[4] { 30524u, 30525u, 30526u, 30527u }), ImmutableCollectionsMarshal.AsImmutableArray(new Vector3[12]
		{
			new Vector3(467.3f, -1.8f, 175.3f),
			new Vector3(466f, -2.1f, 180.6f),
			new Vector3(468.6f, -1.5f, 184.7f),
			new Vector3(390.4f, -1.2f, 211.1f),
			new Vector3(412.9f, 1.5f, 219f),
			new Vector3(403.3f, 1.3f, 221.4f),
			new Vector3(432.3f, -2f, 150.1f),
			new Vector3(437.4f, -1.8f, 150.4f),
			new Vector3(449f, -2.1f, 149.4f),
			new Vector3(458.2f, 2.1f, 213.3f),
			new Vector3(435.1f, 1.8f, 216.5f),
			new Vector3(448f, 2.1f, 217.9f)
		})), new MapGatherArea(142, 155, 23, new Vector3(68.7f, 294.8f, -183.1f), 65, ImmutableCollectionsMarshal.AsImmutableArray(new uint[4] { 30365u, 30366u, 30367u, 30368u }), ImmutableCollectionsMarshal.AsImmutableArray(new Vector3[12]
		{
			new Vector3(105.8f, 289f, -228.7f),
			new Vector3(103f, 287.6f, -207.1f),
			new Vector3(86.4f, 289.3f, -222.1f),
			new Vector3(118.8f, 292.8f, -159.6f),
			new Vector3(109.2f, 295.1f, -145.4f),
			new Vector3(82.2f, 290.7f, -158.5f),
			new Vector3(48.9f, 306.9f, -120.8f),
			new Vector3(43.6f, 294.3f, -160.4f),
			new Vector3(35.1f, 300.9f, -141.9f),
			new Vector3(12.3f, 301f, -217f),
			new Vector3(31.7f, 295.5f, -209.5f),
			new Vector3(46.9f, 294.4f, -226.4f)
		}))),
		new MapGatherGroup(40, ImmutableCollectionsMarshal.AsImmutableArray(new uint[1] { 6688u }), new MapGatherArea(20, 147, 21, new Vector3(10.3f, 8.2f, 328.6f), 83, ImmutableCollectionsMarshal.AsImmutableArray(new uint[4] { 30532u, 30533u, 30534u, 30535u }), ImmutableCollectionsMarshal.AsImmutableArray(new Vector3[12]
		{
			new Vector3(21f, 6f, 316.2f),
			new Vector3(40.3f, 12.3f, 316.3f),
			new Vector3(27.4f, 10.1f, 292.1f),
			new Vector3(67.4f, 10.2f, 372.3f),
			new Vector3(48.8f, 7.8f, 365.4f),
			new Vector3(68.2f, 13.2f, 338.9f),
			new Vector3(-36.6f, 8.6f, 301.9f),
			new Vector3(-7.2f, 6.8f, 293.6f),
			new Vector3(10f, 8.5f, 266.6f),
			new Vector3(-49.6f, 5.1f, 386.9f),
			new Vector3(-44.2f, 5.5f, 350.8f),
			new Vector3(-21.9f, 3.7f, 341.9f)
		})), new MapGatherArea(137, 137, 12, new Vector3(-111.1f, 43.9f, 202.2f), 74, ImmutableCollectionsMarshal.AsImmutableArray(new uint[4] { 30349u, 30350u, 30351u, 30352u }), ImmutableCollectionsMarshal.AsImmutableArray(new Vector3[12]
		{
			new Vector3(-147.9f, 45.9f, 191.1f),
			new Vector3(-120f, 37.6f, 215.7f),
			new Vector3(-92.2f, 37.5f, 213.3f),
			new Vector3(-88.3f, 43f, 192.8f),
			new Vector3(-87.8f, 47.9f, 175.6f),
			new Vector3(-46.5f, 42.2f, 208.9f),
			new Vector3(-87.2f, 39.9f, 240.9f),
			new Vector3(-79.1f, 37.2f, 235.8f),
			new Vector3(-77.1f, 40.4f, 247.4f),
			new Vector3(-178.1f, 51.3f, 188.1f),
			new Vector3(-175.2f, 51f, 163.8f),
			new Vector3(-153.6f, 52.8f, 152.5f)
		})))
	};

	public static ReadOnlySpan<MapGatherGroup> Groups => groups;

	public static uint ClassJobId(Gatherer gatherer)
	{
		if (gatherer != Gatherer.Miner)
		{
			return 17u;
		}
		return 16u;
	}

	public static bool IsGathererClassJob(uint classJobId)
	{
		if (classJobId - 16 <= 1)
		{
			return true;
		}
		return false;
	}

	public static bool CanBeGatheredOut(in MapGatherArea area)
	{
		return area.BaseId != 1019;
	}

	public static bool Contains(ImmutableArray<uint> ids, uint id)
	{
		ReadOnlySpan<uint> readOnlySpan = ids.AsSpan();
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			if (readOnlySpan[i] == id)
			{
				return true;
			}
		}
		return false;
	}
}
