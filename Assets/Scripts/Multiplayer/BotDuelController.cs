using System.Collections;
using UnityEngine;

namespace BlockClash.Multiplayer
{
    public class BotDuelController : MonoBehaviour
    {
        [Header("Bot Rival AI Settings")]
        [SerializeField] private string botName = "ShadowRival_99";
        [SerializeField] private int botElo = 1050;
        [SerializeField] private float botActionInterval = 3.2f;

        private MatchManager battleManager;
        private ulong botBoardBitmask;
        private int botScore;
        private Coroutine sessionRoutine;

        public void StartBotSession(MatchManager manager)
        {
            battleManager = manager;
            StopBotSession();
            sessionRoutine = StartCoroutine(BotSessionRoutine());
        }

        public void StopBotSession()
        {
            if (sessionRoutine != null)
            {
                StopCoroutine(sessionRoutine);
                sessionRoutine = null;
            }
        }

        private IEnumerator BotSessionRoutine()
        {
            yield return new WaitForSeconds(1.2f);

            botBoardBitmask = 0UL;
            botScore = 0;

            if (battleManager == null) yield break;
            battleManager.BeginBattle(botName, botElo);

            while (battleManager != null && battleManager.State == BattleState.InBattle)
            {
                float waitTime = Random.Range(botActionInterval * 0.85f, botActionInterval * 1.25f);
                yield return new WaitForSeconds(waitTime);

                if (battleManager == null || battleManager.State != BattleState.InBattle)
                    yield break;

                int blocksPlaced = Random.Range(2, 5);
                for (int i = 0; i < blocksPlaced; i++)
                {
                    int cellIndex = Random.Range(0, 64);
                    botBoardBitmask |= (1UL << cellIndex);
                }
                botScore += 10;

                if (Random.value < 0.25f)
                {
                    int row = Random.Range(0, 8);
                    for (int x = 0; x < 8; x++)
                    {
                        botBoardBitmask &= ~(1UL << (row * 8 + x));
                    }
                    botScore += 100;
                    battleManager.ReceiveGarbageAttack(1);
                }

                battleManager.UpdateOpponentBoardAndScore(botBoardBitmask, botScore);

                if (CountBits(botBoardBitmask) >= 56)
                {
                    StopBotSession();
                    battleManager.NotifyOpponentBoardLocked(botScore);
                    yield break;
                }
            }
        }

        public void ApplyGarbageFromPlayer(int garbageCount)
        {
            if (battleManager == null || battleManager.State != BattleState.InBattle) return;

            for (int i = 0; i < garbageCount * 3; i++)
            {
                int randCell = Random.Range(0, 64);
                botBoardBitmask |= (1UL << randCell);
            }

            battleManager.UpdateOpponentBoardAndScore(botBoardBitmask, botScore);

            if (CountBits(botBoardBitmask) >= 52)
            {
                StopBotSession();
                battleManager.NotifyOpponentBoardLocked(botScore);
            }
        }

        private int CountBits(ulong n)
        {
            int count = 0;
            while (n > 0)
            {
                count += (int)(n & 1UL);
                n >>= 1;
            }
            return count;
        }
    }
}
