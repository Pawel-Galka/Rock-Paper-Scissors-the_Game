using System.Collections;
using TheRPS.Cards;
using UnityEngine;

namespace TheRPS.Presentation
{
    public class AmbientTable : MonoBehaviour
    {
        [SerializeField] private HandPuppet[] hands = new HandPuppet[2];
        [SerializeField] private CasinoGuard guard;
        [Tooltip("Pause between rounds, in seconds (random in this range).")]
        [SerializeField] private Vector2 pause = new Vector2(4f, 11f);
        [SerializeField] private float showSeconds = 2.6f;

        private static readonly CardSymbol[] Symbols = { CardSymbol.Rock, CardSymbol.Paper, CardSymbol.Scissors };

        private IEnumerator Start()
        {
            if (hands.Length < 2 || hands[0] == null || hands[1] == null) yield break;

            yield return new WaitForSeconds(Random.Range(0f, pause.y));

            while (true)
            {
                CardSymbol first = Symbols[Random.Range(0, Symbols.Length)];
                CardSymbol second = Symbols[Random.Range(0, Symbols.Length)];
                hands[0].Throw(first);
                hands[1].Throw(second);

                yield return new WaitForSeconds(1.4f);

                int result = RpsRules.Compare(first, second);
                if (result != 0 && guard != null)
                {
                    guard.GestureAt(hands[result > 0 ? 0 : 1].transform.position);
                }

                yield return new WaitForSeconds(showSeconds);
                hands[0].Relax();
                hands[1].Relax();

                yield return new WaitForSeconds(Random.Range(pause.x, pause.y));
            }
        }
    }
}
