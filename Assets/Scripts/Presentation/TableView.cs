using System.Collections;
using TheRPS.Cards;
using TheRPS.Gameplay;
using TheRPS.Networking;
using TMPro;
using UnityEngine;

namespace TheRPS.Presentation
{
    public class TableView : MonoBehaviour
    {
        [Tooltip("Index 0 = player 1 (host), index 1 = player 2.")]
        [SerializeField] private HandPuppet[] hands = new HandPuppet[2];
        [Tooltip("Where the camera sits for each player. Index 0 = player 1, index 1 = player 2.")]
        [SerializeField] private Transform[] cameraAnchors = new Transform[2];
        [SerializeField] private Camera viewCamera;
        [Tooltip("Guard at this table: gestures at the winner of each clash.")]
        [SerializeField] private CasinoGuard guard;
        [Tooltip("Delay before the guard reacts, so the hands have shown their shapes first.")]
        [SerializeField] private float guardDelay = 1.3f;

        [Header("Hit feedback")]
        [Tooltip("Camera shake when YOU take the hit (scaled up a little with the damage).")]
        [SerializeField] private float shakeWhenHit = 0.22f;
        [Tooltip("Camera shake when your opponent takes the hit.")]
        [SerializeField] private float shakeWhenHitting = 0.09f;
        [SerializeField] private float shakeOnTie = 0.06f;
        [SerializeField] private Color damageColor = new Color(1f, 0.27f, 0.22f, 1f);
        [SerializeField] private Color tieColor = new Color(0.918f, 0.345f, 0.047f, 1f);
        [SerializeField] private Color burnColor = new Color(1f, 0.62f, 0.15f, 1f);

        [Header("Labels")]
        [Tooltip("Font for nicknames and damage numbers above the hands.")]
        [SerializeField] private TMP_FontAsset labelFont;
        [Tooltip("Height of a clenched fist above the hand's pivot (the hand is a fist most of the time).")]
        [SerializeField] private float fistHeight = 1.05f;
        [Tooltip("Nickname height above the top of the fist, in world units.")]
        [SerializeField] private float nameHeight = 0.3f;
        [SerializeField] private Color localNameColor = new Color(0.918f, 0.345f, 0.047f, 1f);
        [Tooltip("Opponent's nickname: a bright colour that stands out against the casino walls.")]
        [SerializeField] private Color opponentNameplateColor = new Color(0.25f, 0.9f, 1f, 1f);

        private GameManager game;
        private int cameraSlot = -1;
        private TableCamera tableCamera;
        private Coroutine impactRoutine;

        private readonly TextMeshPro[] nameplates = new TextMeshPro[2];

        private readonly TextMeshPro[,] typingDots = new TextMeshPro[2, 3];

        private const float DotSpacing = 0.13f;
        private const float DotHop = 0.09f;
        private const float DotGap = 0.09f;
        private const float DotStagger = 0.13f;
        private const float DotJump = 0.28f;
        private const float DotCycle = 1.15f;
        private readonly bool[] typingSlots = new bool[2];
        private char dotGlyph = '.';
        private readonly float[] handTops = new float[2];
        private readonly string[] shownNames = new string[2];
        private int shownLocalSlot = -2;

        private void Start()
        {
            if (viewCamera == null) viewCamera = Camera.main;
            if (viewCamera != null)
            {
                tableCamera = viewCamera.GetComponent<TableCamera>();
                if (tableCamera == null) tableCamera = viewCamera.gameObject.AddComponent<TableCamera>();
            }

            PlaceCamera(0, snap: true);
            CreateNameplates();
        }

        private void OnDestroy()
        {
            Unbind();
        }

        private void Update()
        {
            if (game == null && GameManager.Instance != null && GameManager.Instance.IsSpawned)
            {
                Bind(GameManager.Instance);
            }

            if (game != null && game.LocalSlot >= 0 && game.LocalSlot != cameraSlot)
            {
                PlaceCamera(game.LocalSlot, snap: true);
            }

            UpdateNameplates();
        }

        private void LateUpdate()
        {
            Camera cam = viewCamera;
            for (int slot = 0; slot < 2; slot++)
            {
                TextMeshPro plate = nameplates[slot];
                if (plate == null || hands[slot] == null) continue;
                Vector3 hand = hands[slot].transform.position;
                plate.transform.position = new Vector3(hand.x, handTops[slot] + (hand.y - hands[slot].RestPosition.y) + nameHeight, hand.z);
                if (cam != null) plate.transform.rotation = Quaternion.LookRotation(plate.transform.position - cam.transform.position);

                bool show = typingSlots[slot] && plate.gameObject.activeSelf;

                Transform plateTransform = plate.transform;
                float nameTop = plate.textBounds.size.y > 0f ? plate.textBounds.max.y * plateTransform.lossyScale.y : 0.25f;
                Vector3 baseline = plateTransform.position + plateTransform.up * (nameTop + DotGap);
                float time = Time.unscaledTime % DotCycle;

                for (int i = 0; i < 3; i++)
                {
                    TextMeshPro dot = typingDots[slot, i];
                    if (dot == null) continue;
                    if (dot.gameObject.activeSelf != show) dot.gameObject.SetActive(show);
                    if (!show) continue;

                    float t = (time - i * DotStagger) / DotJump;
                    float jump = t > 0f && t < 1f ? Mathf.Sin(t * Mathf.PI) : 0f;

                    Vector3 position = baseline + plateTransform.right * ((i - 1) * DotSpacing) + plateTransform.up * (jump * DotHop);
                    dot.transform.SetPositionAndRotation(position, plateTransform.rotation);
                    Color color = plate.color;
                    color.a *= 0.7f + 0.3f * jump;
                    dot.color = color;
                }
            }
        }

        private void Bind(GameManager manager)
        {
            game = manager;
            game.ClashResolved += OnClashResolved;
            game.PhaseChanged += OnPhaseChanged;
        }

        private void Unbind()
        {
            if (game == null) return;
            game.ClashResolved -= OnClashResolved;
            game.PhaseChanged -= OnPhaseChanged;
            game = null;
        }

        private void PlaceCamera(int slot, bool snap)
        {
            Transform anchor = cameraAnchors[slot];
            if (viewCamera == null || anchor == null) return;

            if (tableCamera != null) tableCamera.SetSeat(anchor, snap);
            else viewCamera.transform.SetPositionAndRotation(anchor.position, anchor.rotation);
            cameraSlot = slot;
        }

        private void OnClashResolved(ClashResult clash)
        {
            for (int slot = 0; slot < hands.Length; slot++)
            {
                if (hands[slot] == null) continue;

                CardSymbol symbol = clash.BurnedOf(slot) ? CardSymbol.None : CardDatabase.SymbolOf(clash.ActiveCardOf(slot));
                hands[slot].Throw(symbol);
            }

            if (impactRoutine != null) StopCoroutine(impactRoutine);
            impactRoutine = StartCoroutine(Impact(clash));

            if (guard != null && clash.Winner != ClashResult.NoWinner && hands[clash.Winner] != null)
            {
                StartCoroutine(GestureAtWinner(hands[clash.Winner].transform.position));
            }
        }

        private IEnumerator Impact(ClashResult clash)
        {
            float wait = hands[0] != null ? hands[0].ThrowDuration : 0.25f;
            yield return new WaitForSeconds(wait);

            int me = game != null ? game.LocalSlot : 0;

            for (int slot = 0; slot < 2; slot++)
            {
                if (clash.BurnedOf(slot) && clash.CardOf(slot) != CardType.None && hands[slot] != null)
                {
                    Popup(slot, "BURNED!", burnColor, 3.4f);
                }
            }

            if (clash.Winner != ClashResult.NoWinner)
            {
                int winner = clash.Winner;
                int loser = 1 - winner;
                if (hands[winner] == null || hands[loser] == null) yield break;

                hands[winner].Strike(hands[loser].RestPosition);
                yield return new WaitForSeconds(0.06f);

                float power = clash.Damage / 5f;
                hands[loser].TakeHit(hands[winner].RestPosition, power);
                Popup(loser, "-" + clash.Damage, damageColor, Mathf.Lerp(4.2f, 7f, Mathf.Clamp01((clash.Damage - 5f) / 20f)));

                if (tableCamera != null)
                {
                    float scale = Mathf.Lerp(1f, 1.8f, Mathf.Clamp01((clash.Damage - 5f) / 20f));
                    if (loser == me) tableCamera.Shake(shakeWhenHit * scale, 0.5f);
                    else tableCamera.Shake(shakeWhenHitting * scale, 0.3f);
                }
            }
            else if (clash.Tie && hands[0] != null && hands[1] != null)
            {
                hands[0].Bump(hands[1].RestPosition);
                hands[1].Bump(hands[0].RestPosition);
                Popup(0, "TIE!", tieColor, 3.6f, midpoint: true);
                if (tableCamera != null) tableCamera.Shake(shakeOnTie, 0.25f);
            }

            impactRoutine = null;
        }

        private IEnumerator GestureAtWinner(Vector3 winnerPosition)
        {
            yield return new WaitForSeconds(guardDelay);
            guard.GestureAt(winnerPosition);
        }

        private void OnPhaseChanged(GamePhase phase)
        {
            if (phase == GamePhase.Reveal || phase == GamePhase.GameOver) return;

            foreach (HandPuppet hand in hands)
            {
                if (hand != null) hand.Relax();
            }
        }

        private void Popup(int slot, string text, Color color, float size, bool midpoint = false)
        {
            if (hands[slot] == null) return;

            Vector3 position = hands[slot].RestPosition;
            if (midpoint && hands[1 - slot] != null) position = (position + hands[1 - slot].RestPosition) * 0.5f;
            position.y = handTops[slot] - 0.35f;

            TextMeshPro label = CreateLabel("Popup " + text, text, color, size);
            label.transform.position = position;
            StartCoroutine(AnimatePopup(label));
        }

        private IEnumerator AnimatePopup(TextMeshPro label)
        {
            const float duration = 1.3f;
            Vector3 start = label.transform.position;
            Vector3 drift = new Vector3(Random.Range(-0.25f, 0.25f), 0f, Random.Range(-0.25f, 0.25f));
            Color color = label.color;

            for (float t = 0f; t < duration && label != null; t += Time.deltaTime)
            {
                float k = t / duration;

                float pop = k < 0.15f ? Mathf.Lerp(0.2f, 1.35f, k / 0.15f) : Mathf.Lerp(1.35f, 1f, Mathf.Clamp01((k - 0.15f) / 0.15f));
                label.transform.localScale = Vector3.one * pop;
                label.transform.position = start + Vector3.up * (0.55f * EaseOut(k)) + drift * k;
                if (viewCamera != null) label.transform.rotation = Quaternion.LookRotation(label.transform.position - viewCamera.transform.position);
                color.a = k < 0.65f ? 1f : 1f - (k - 0.65f) / 0.35f;
                label.color = color;
                yield return null;
            }

            if (label != null) Destroy(label.gameObject);
        }

        private void CreateNameplates()
        {
            for (int slot = 0; slot < 2; slot++)
            {
                if (hands[slot] == null) continue;

                handTops[slot] = hands[slot].RestPosition.y + fistHeight;

                TextMeshPro plate = CreateLabel("Nameplate P" + (slot + 1), "", opponentNameplateColor, 2.6f);
                plate.transform.SetParent(transform, true);
                plate.gameObject.SetActive(false);
                nameplates[slot] = plate;

                if (labelFont != null && labelFont.HasCharacter('•', true)) dotGlyph = '•';
                for (int i = 0; i < 3; i++)
                {
                    TextMeshPro dot = CreateLabel("Typing P" + (slot + 1) + " dot " + (i + 1), dotGlyph.ToString(), opponentNameplateColor, 3.2f);
                    dot.alignment = TextAlignmentOptions.Center;
                    dot.rectTransform.sizeDelta = new Vector2(0.5f, 0.5f);
                    dot.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    dot.gameObject.SetActive(false);
                    typingDots[slot, i] = dot;
                }
            }
        }

        private void UpdateNameplates()
        {
            if (game == null || !game.IsSpawned) return;

            int me = game.LocalSlot;
            for (int slot = 0; slot < 2; slot++)
            {
                TextMeshPro plate = nameplates[slot];
                if (plate == null) continue;

                PlayerPublicState state = game.GetPlayer(slot);
                string name = state.Assigned ? game.GetPlayerName(slot) : "";

                typingSlots[slot] = state.Assigned && name.Length > 0 && ChatService.IsClientTyping(state.ClientId);

                string text = name.ToUpperInvariant();
                if (text == shownNames[slot] && me == shownLocalSlot) continue;

                shownNames[slot] = text;
                plate.gameObject.SetActive(name.Length > 0);
                bool mine = slot == me;

                plate.text = text;
                plate.color = mine ? localNameColor : opponentNameplateColor;
            }

            shownLocalSlot = me;
        }

        private TextMeshPro CreateLabel(string objectName, string text, Color color, float size)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            var label = go.AddComponent<TextMeshPro>();
            if (labelFont != null) label.font = labelFont;
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAlignmentOptions.Bottom;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.rectTransform.sizeDelta = new Vector2(8f, 2f);
            label.rectTransform.pivot = new Vector2(0.5f, 0f);
            label.outlineWidth = 0.14f;
            label.outlineColor = new Color32(0, 0, 0, 220);
            return label;
        }

        private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);
    }
}
