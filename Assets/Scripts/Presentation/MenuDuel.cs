using System.Collections;
using TheRPS.Cards;
using TheRPS.UI;
using UnityEngine;

namespace TheRPS.Presentation
{
    public class MenuDuel : MonoBehaviour
    {
        [SerializeField] private HandPuppet[] hands = new HandPuppet[2];
        [SerializeField] private CasinoGuard guard;
        [SerializeField] private MenuStage stage;

        [Header("Timing")]
        [Tooltip("Pause between rounds, in seconds (random in this range).")]
        [SerializeField] private Vector2 pause = new Vector2(1.2f, 2.4f);
        [Tooltip("How long the shapes stay up after the clash.")]
        [SerializeField] private float showSeconds = 2.2f;
        [SerializeField] private float guardDelay = 0.45f;
        [Tooltip("Chance to re-pick a tie, so most rounds have a winner.")]
        [Range(0f, 1f)] [SerializeField] private float avoidTies = 0.6f;

        [Header("Impact")]
        [SerializeField] private Vector2 hitPower = new Vector2(1f, 2f);
        [SerializeField] private float shakeOnHit = 0.16f;
        [SerializeField] private float shakeOnTie = 0.05f;

        private static readonly CardSymbol[] Symbols = { CardSymbol.Rock, CardSymbol.Paper, CardSymbol.Scissors };

        private IEnumerator Start()
        {
            if (hands.Length < 2 || hands[0] == null || hands[1] == null) yield break;

            while (IntroSplash.IsCovering) yield return null;
            yield return new WaitForSeconds(0.9f);

            while (true)
            {
                CardSymbol first = Symbols[Random.Range(0, Symbols.Length)];
                CardSymbol second = Symbols[Random.Range(0, Symbols.Length)];
                if (first == second && Random.value < avoidTies) second = Symbols[(System.Array.IndexOf(Symbols, first) + Random.Range(1, 3)) % 3];

                hands[0].Throw(first);
                hands[1].Throw(second);
                yield return new WaitForSeconds(hands[0].ThrowDuration);

                int result = RpsRules.Compare(first, second);
                if (result != 0)
                {
                    HandPuppet winner = hands[result > 0 ? 0 : 1];
                    HandPuppet loser = hands[result > 0 ? 1 : 0];

                    winner.Strike(loser.RestPosition);
                    yield return new WaitForSeconds(0.06f);
                    loser.TakeHit(winner.RestPosition, Random.Range(hitPower.x, hitPower.y));
                    if (stage != null) stage.Shake(shakeOnHit);
                    StartCoroutine(Gesture(winner.RestPosition));
                }
                else
                {
                    hands[0].Bump(hands[1].RestPosition);
                    hands[1].Bump(hands[0].RestPosition);
                    if (stage != null) stage.Shake(shakeOnTie);
                }

                yield return new WaitForSeconds(showSeconds);
                hands[0].Relax();
                hands[1].Relax();
                yield return new WaitForSeconds(Random.Range(pause.x, pause.y));
            }
        }

        private IEnumerator Gesture(Vector3 winner)
        {
            if (guard == null) yield break;
            yield return new WaitForSeconds(guardDelay);
            guard.GestureAt(winner);
        }
    }
}
