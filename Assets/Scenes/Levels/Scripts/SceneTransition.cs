using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneTransition : MonoBehaviour
{
    // ---------- AJUSTES (mexa à vontade) ----------
    const int Columns = 24;     // mais colunas = quadrados menores
    const float ShakeTime = 0.9f;   // duração do tremor + flash
    const float ShakeMax = 0.25f;  // força máxima do tremor
    const float CoverSpread = 0.7f;   // tempo que a onda leva pra cobrir a tela
    const float CellTime = 0.3f;   // tempo de cada quadrado
    const float HoldTime = 0.35f;  // tela preta antes de revelar
    static readonly Color TileColor = new Color(0.05f, 0.03f, 0.1f); // preto arroxeado

    // ----------------------------------------------
    static SceneTransition instance;
    public static bool IsRunning { get; private set; }

    Canvas canvas;
    Image flash;
    RectTransform[] cells;
    float[] coverDelay;
    float[] revealDelay;

    public static void Go(string sceneName, bool comFlash = true)
    {
        if (IsRunning) return;

        if (instance == null)
        {
            var go = new GameObject("SceneTransition");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<SceneTransition>();
        }
        instance.StartCoroutine(instance.Run(sceneName, comFlash));
    }

    IEnumerator Run(string sceneName, bool comFlash)
    {
        IsRunning = true;
        BuildOverlay();

        if (comFlash) yield return ShakeAndFlash();   // 1. tremor + flash (só se pedido)
        yield return AnimateTiles(true);              // 2. quadrados cobrem tudo

        flash.color = new Color(1, 1, 1, 0);

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        while (!op.isDone) yield return null;

        Time.timeScale = 1f;   // despausa só agora, com a nova cena já carregada

        yield return new WaitForSecondsRealtime(HoldTime);


        yield return new WaitForSecondsRealtime(HoldTime);
        yield return AnimateTiles(false);             // 3. revela a fase

        Destroy(canvas.gameObject);
        IsRunning = false;
    }
    // ---------- FASE 1: tremor + flash ----------
    IEnumerator ShakeAndFlash()
    {
        Camera cam = Camera.main;
        Vector3 origin = cam ? cam.transform.position : Vector3.zero;

        for (float t = 0f; t < ShakeTime; t += Time.unscaledDeltaTime)
        {
            float k = t / ShakeTime;

            if (cam)
            {
                float force = Mathf.Lerp(0.02f, ShakeMax, k * k);
                Vector2 r = Random.insideUnitCircle * force;
                cam.transform.position = origin + new Vector3(r.x, r.y, 0);
            }

            float a;
            if (k < 0.7f) a = (Mathf.Sin(k * k * 60f) * 0.5f + 0.5f) * k * 0.6f; // piscadas cada vez mais rápidas
            else a = Mathf.InverseLerp(0.7f, 1f, k);                    // clarão final
            flash.color = new Color(1, 1, 1, a);

            yield return null;
        }

        if (cam) cam.transform.position = origin;
        flash.color = Color.white;
    }

    // ---------- FASES 2 e 3: quadrados ----------
    IEnumerator AnimateTiles(bool cover)
    {
        float[] delays = cover ? coverDelay : revealDelay;
        float total = CoverSpread + CellTime + 0.2f;

        for (float t = 0f; t < total; t += Time.unscaledDeltaTime)
        {
            for (int i = 0; i < cells.Length; i++)
            {
                float k = Mathf.Clamp01((t - delays[i]) / CellTime);
                k = k * k * (3f - 2f * k);          // suaviza
                float s = cover ? k : 1f - k;

                cells[i].localScale = new Vector3(s, s, 1f);
                cells[i].localRotation = Quaternion.Euler(0, 0, (1f - s) * 90f); // gira enquanto cresce
            }
            yield return null;
        }

        for (int i = 0; i < cells.Length; i++)
        {
            float s = cover ? 1f : 0f;
            cells[i].localScale = new Vector3(s, s, 1f);
            cells[i].localRotation = Quaternion.identity;
        }
    }

    // ---------- Monta o overlay ----------
    void BuildOverlay()
    {
        if (canvas != null) Destroy(canvas.gameObject);

        var go = new GameObject("TransitionCanvas");
        go.transform.SetParent(transform, false);
        canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        // flash branco (fica atrás dos quadrados)
        flash = NewImage("Flash", go.transform, new Color(1, 1, 1, 0));
        var fr = flash.rectTransform;
        fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one;
        fr.offsetMin = fr.offsetMax = Vector2.zero;
        flash.raycastTarget = false;

        int cols = Columns;
        int rows = Mathf.Max(1, Mathf.RoundToInt(cols * (float)Screen.height / Screen.width));

        cells = new RectTransform[cols * rows];
        coverDelay = new float[cells.Length];
        revealDelay = new float[cells.Length];

        int n = 0;
        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < cols; x++, n++)
            {
                Image img = NewImage("Tile", go.transform, TileColor);
                img.raycastTarget = false;

                RectTransform rt = img.rectTransform;
                rt.anchorMin = new Vector2((float)x / cols, (float)y / rows);
                rt.anchorMax = new Vector2((float)(x + 1) / cols, (float)(y + 1) / rows);
                rt.offsetMin = new Vector2(-1, -1);   // sobreposição pra não aparecer fresta
                rt.offsetMax = new Vector2(1, 1);
                rt.localScale = Vector3.zero;
                cells[n] = rt;

                float cx = (x + 0.5f) / cols;
                float cy = (y + 0.5f) / rows;

                // cobrir: do centro pra fora
                float dist = Vector2.Distance(new Vector2(cx, cy), new Vector2(0.5f, 0.5f)) / 0.707f;
                coverDelay[n] = dist * CoverSpread + Random.value * 0.15f;

                // revelar: na diagonal, de cima-esquerda pra baixo-direita
                float diag = (cx + (1f - cy)) / 2f;
                revealDelay[n] = diag * CoverSpread + Random.value * 0.15f;
            }
        }
    }

    static Image NewImage(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        img.color = color;
        return img;
    }
}