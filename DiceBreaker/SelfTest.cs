namespace DiceBreaker;

public static class SelfTest
{
    private static void Check(bool value, string name)
    {
        if (!value)
            throw new InvalidOperationException("테스트 실패: " + name);

        Console.WriteLine("[PASS] " + name);
    }

    private static BattleSystem Prepare(int[] dice, ItemId item)
    {
        var b = new BattleSystem();
        b.New();
        b.State.Dice.Values = (int[])dice.Clone();
        b.State.Dice.Rolled = true;
        b.State.Inventory.Add(item);
        return b;
    }

    public static void Run()
    {
        // 1. 기존 족보 테스트
        var tests = new (int[], Hand, int)[]
        {
            ([1,2,3,5,6], Hand.None, 17),
            ([2,2,3,5,6], Hand.Pair, 27),
            ([2,2,5,5,6], Hand.TwoPair, 40),
            ([3,3,3,5,6], Hand.Triple, 50),
            ([1,2,3,4,6], Hand.SmallStraight, 48),
            ([4,4,4,6,6], Hand.FullHouse, 84),
            ([5,5,5,5,2], Hand.Four, 88),
            ([2,3,4,5,6], Hand.LargeStraight, 90),
            ([6,6,6,6,6], Hand.Yacht, 180)
        };

        foreach (var (dice, kind, score) in tests)
        {
            var result = HandEvaluator.Evaluate(dice);
            Check(result.Kind == kind &&
                  result.Score == score, kind.ToString());
        }

        // 2. 주사위 굴리기 테스트
        var b = new BattleSystem();
        b.New();
        b.Roll();

        Check(b.State.Dice.RollsLeft == 2 &&
              b.State.Dice.Rolled, "최초 굴리기");

        b.Roll();
        Check(b.State.Dice.RollsLeft == 2,
              "선택 없는 리롤");

        b.State.Dice.Selected[0] = true;
        b.Roll();

        Check(b.State.Dice.RollsLeft == 1,
              "선택 리롤");

        // 3. 깨진 주사위 테스트
        int[] multipliers = [2, 3, 4, 5, 6, 7, 8, 9, 12];

        foreach (var (dice, kind, score) in tests)
        {
            b = Prepare(dice, ItemId.Cracked);
            b.Use(ItemId.Cracked, 0);

            int next = Math.Min((int)kind + 1,
                                (int)Hand.Yacht);

            int expected = dice.Sum() *
                           multipliers[next] / 2;

            Check(b.EffectiveHand().Kind == (Hand)next &&
                  b.Result(true) == expected &&
                  b.Result(false) == expected,
                  $"깨진 주사위: {kind} -> {(Hand)next}");
        }

        // 4. 묻고 더블로 테스트
        b = Prepare([6, 6, 6, 6, 6], ItemId.Double);
        b.Use(ItemId.Double, 0);

        Check(b.Result(true) == 360,
              "묻고 더블로 공격 2배");

        Check(b.Result(false) == 180,
              "묻고 더블로 방어 배율 유지");

        b.Resolve(true);

        Check(b.State.Scene == Scene.Shop,
              "보스 처치");

        b.NextStage();

        Check(b.State.StageIndex == 1 &&
              b.State.Dice.RollsLeft == 3,
              "다음 스테이지");

        // 홀수 합계의 소수점 처리 검증
        b = Prepare([2, 2, 3, 4, 6], ItemId.Double);
        b.Use(ItemId.Double, 0);

        Check(b.Result(true) == 50,
              "묻고 더블로 정수 점수 2배");

        // 5. 대물 주사위 테스트
        b = Prepare([6, 6, 3, 6, 6], ItemId.Big);
        b.Use(ItemId.Big, 2);

        Check(b.State.Dice.Values[2] == 6,
              "대물 주사위 눈금 변경");

        Check(b.EffectiveHand().Kind == Hand.Yacht &&
              b.Result(true) == 180,
              "대물 주사위 족보 재계산");

        // 6. 핏빛 주사위 테스트
        b = Prepare([2, 2, 3, 5, 6], ItemId.Blood);

        b.State.Player.Hp = 30;
        b.State.Player.Shield = 150;
        b.Use(ItemId.Blood, 0);
        b.Resolve(true);

        Check(b.State.Player.Hp == 57,
              "핏빛 주사위 피해량 100% 회복");

        // 실제 피해량 기준 회복
        b = Prepare([6, 6, 6, 6, 6], ItemId.Blood);

        b.State.Player.Hp = 40;
        b.State.Boss.Hp = 20;
        b.Use(ItemId.Blood, 0);
        b.Resolve(true);

        Check(b.State.Player.Hp == 60,
              "핏빛 주사위 초과 피해 제외");

        // 최대 체력 초과 회복 방지
        b = Prepare([6, 6, 6, 6, 6], ItemId.Blood);

        b.State.Player.Hp = 140;
        b.State.Boss.Hp = 20;
        b.Use(ItemId.Blood, 0);
        b.Resolve(true);

        Check(b.State.Player.Hp ==
              b.State.Player.MaxHp,
              "최대 체력 초과 회복 방지");

        Console.WriteLine();
        Console.WriteLine("Self-test PASS");
    }
}