using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DialogueSystem;

public class CutsceneController : MonoBehaviour
{
    [Header("Referências")]
    [SerializeField] private DialogueManager dialogue;
    [SerializeField] private Transform vini;
    [SerializeField] private Transform cientista;
    [SerializeField] private Transform maquina;
    [SerializeField] private SpriteFrameAnimator viniAnim;

    [Header("Movimento")]
    [SerializeField] private Transform viniDestino;
    [SerializeField] private float viniSpeed = 2f;

    [Header("Mini pulo")]
    [SerializeField] private float hopHeight = 0.15f;
    [SerializeField] private float hopTime = 0.18f;

    [Header("Fim da cutscene")]
    [SerializeField] private string menuScene = "Menu";

    private readonly Dictionary<Transform, float> baseY = new Dictionary<Transform, float>();
    private readonly Dictionary<Transform, Coroutine> hops = new Dictionary<Transform, Coroutine>();

    private void OnEnable()
    {
        dialogue.OnLineShown += HopSpeaker;
        dialogue.OnDialogueEnded += GoToMenu;
        dialogue.ActionHandler = HandleAction;
    }

    private void OnDisable()
    {
        dialogue.OnLineShown -= HopSpeaker;
        dialogue.OnDialogueEnded -= GoToMenu;
        dialogue.ActionHandler = null;
    }

    private void GoToMenu()
    {
        SceneTransition.Go(menuScene);
    }

    // ---------- AÇÕES (nomes iguais ao campo "Action After", em minúsculo) ----------
    private IEnumerator HandleAction(string id)
    {
        Debug.Log("Ação recebida: [" + id + "]");

        switch (id)
        {
            case "andar":
                yield return MoveTo(vini, viniDestino.position, viniAnim);
                break;
            case "girar":
                yield return SpinIntoMachine();
                break;
            case "sumir":
                maquina.gameObject.SetActive(false);
                yield return new WaitForSeconds(0.5f);
                break;
            default:
                Debug.LogWarning("Ação desconhecida: " + id);
                break;
        }
    }

    private IEnumerator MoveTo(Transform t, Vector3 target, SpriteFrameAnimator anim)
    {
        target.z = t.position.z;

        // vira o sprite pra direção do movimento
        SpriteRenderer sr = t.GetComponentInChildren<SpriteRenderer>();
        if (sr) sr.flipX = target.x < t.position.x;

        if (anim) anim.PlayWalk();

        while ((t.position - target).sqrMagnitude > 0.0001f)
        {
            t.position = Vector3.MoveTowards(t.position, target, viniSpeed * Time.deltaTime);
            yield return null;
        }

        if (anim) anim.PlayIdle();
    }

    private IEnumerator SpinIntoMachine()
    {
        Vector3 startPos = cientista.position;
        Vector3 startScale = cientista.localScale;
        float duration = 1.5f;

        for (float k = 0f; k < 1f; k += Time.deltaTime / duration)
        {
            cientista.position = Vector3.Lerp(startPos, maquina.position, k);
            cientista.localScale = Vector3.Lerp(startScale, Vector3.zero, k);
            cientista.rotation = Quaternion.Euler(0, 0, 720f * k);
            yield return null;
        }

        cientista.gameObject.SetActive(false);
        yield return new WaitForSeconds(0.3f);
    }

    // ---------- MINI PULOS ----------
    private void HopSpeaker(Line line)
    {
        Transform t = null;
        if (line.speakerName == "Vinicius") t = vini;
        else if (line.speakerName == "Cientista") t = cientista;
        if (t != null && t.gameObject.activeInHierarchy) Hop(t);
    }

    private void Hop(Transform t)
    {
        if (hops.TryGetValue(t, out Coroutine running) && running != null)
        {
            StopCoroutine(running);
            Vector3 p = t.position;
            p.y = baseY[t];
            t.position = p;
        }
        else
        {
            baseY[t] = t.position.y;
        }
        hops[t] = StartCoroutine(HopRoutine(t));
    }

    private IEnumerator HopRoutine(Transform t)
    {
        float y0 = baseY[t];
        float time = 0f;

        while (time < hopTime)
        {
            time += Time.deltaTime;
            float k = Mathf.Sin(Mathf.Clamp01(time / hopTime) * Mathf.PI);
            Vector3 p = t.position;
            p.y = y0 + k * hopHeight;
            t.position = p;
            yield return null;
        }

        Vector3 end = t.position;
        end.y = y0;
        t.position = end;
        hops[t] = null;
    }
}