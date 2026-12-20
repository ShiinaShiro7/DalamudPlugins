using System;

namespace ShiroAutoTreasureMaps.Core.Dungeon;

// A tie resets the base. The player must guess again but cannot cash out.
internal static class HighLowSolver
{
	public enum Move
	{
		Stop,
		Higher,
		Lower
	}

	public readonly struct Decision
	{
		public readonly Move Action;
		public readonly decimal HigherValue;
		public readonly decimal LowerValue;
		public readonly decimal Value;

		internal Decision(int pot, decimal higher, decimal lower, bool canStop = true)
		{
			HigherValue = higher;
			LowerValue = lower;
			decimal bestGuess = Math.Max(higher, lower);
			bool stop = canStop && (decimal)pot >= bestGuess;
			Value = stop ? pot : bestGuess;
			Action = stop ? Move.Stop : (higher >= lower ? Move.Higher : Move.Lower);
		}
	}

	private const int Count = 9;

	// After a reset, optimal guesses win 56 of 72 unequal pairs.
	// Maximum round win probability = 8/9 + (1/9)(56/72) = 79/81.
	// For p >= 40, (p+1)*79/81 < p at every subsequent pot too.
	private const int Tail = 40;

	private static readonly Decision[][] Rows = BuildRows();

	public static Decision Solve(int pot, int baseNumber)
	{
		if (pot < 1)
		{
			throw new ArgumentOutOfRangeException(nameof(pot));
		}
		if (baseNumber < 1 || baseNumber > Count)
		{
			throw new ArgumentOutOfRangeException(nameof(baseNumber));
		}
		if (pot < Tail)
		{
			return Rows[pot][baseNumber];
		}
		decimal win = pot + 1m;
		decimal tie = win * 7m / 9m;
		return new Decision(pot, ((Count - baseNumber) * win + tie) / Count, ((baseNumber - 1) * win + tie) / Count);
	}

	public static Decision SolveAfterTie(int pot, int newBaseNumber)
	{
		Decision decision = Solve(pot, newBaseNumber);
		return new Decision(pot, decision.HigherValue, decision.LowerValue, canStop: false);
	}

	public static decimal ExpectedBeforeBase(int pot = 1)
	{
		decimal total = 0m;
		for (int b = 1; b <= Count; b++)
		{
			total += Solve(pot, b).Value;
		}
		return total / Count;
	}

	private static Decision[][] BuildRows()
	{
		Decision[][] rows = new Decision[Tail + 1][];
		for (int p = Tail - 1; p >= 1; p--)
		{
			Decision[] row = rows[p] = new Decision[Count + 1];
			// Reflection around 5 maps higher to lower with identical payouts.
			decimal[] lower = new decimal[Count + 1];
			for (int b = 2; b <= Count; b++)
			{
				decimal win = p + 1 == Tail ? Tail : rows[p + 1][b - 1].Value;
				lower[b] = lower[b - 1] + win;
			}

			// T = sum_b(max(higher[b], lower[b]) + T) / 81.
			// Solve for T to include repeated ties without a retry limit.
			decimal tie = 0m;
			for (int b = 1; b <= Count; b++)
			{
				tie += Math.Max(lower[Count + 1 - b], lower[b]);
			}
			tie /= Count * (Count - 1);
			for (int b = 1; b <= Count; b++)
			{
				row[b] = new Decision(p, (lower[Count + 1 - b] + tie) / Count, (lower[b] + tie) / Count);
			}
		}
		return rows;
	}
}
