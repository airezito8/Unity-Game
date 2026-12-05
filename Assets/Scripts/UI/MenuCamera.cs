using UnityEngine;

/// <summary>
/// Câmara cinematográfica do menu: enquadra o soldado em exibição na plataforma
/// central, com uma deriva lenta e frontal enquanto o menu está aberto.
/// </summary>
public class MenuCamera : MonoBehaviour
{
    Camera cam;
    Camera playerCam;
    float t = 1.7f;

    static readonly Vector3 FallbackTarget = new Vector3(1.4f, 2.05f, 3.2f);

    void Awake()
    {
        cam = GetComponent<Camera>();
        if (cam == null) enabled = false;
    }

    void LateUpdate()
    {
        var gm = GameManager.I;
        bool menu = gm == null || gm.State == GameState.Menu;

        if (playerCam == null && FPSController.I != null && FPSController.I.cam != null)
            playerCam = FPSController.I.cam;

        if (cam != null) cam.enabled = menu;
        if (playerCam != null) playerCam.enabled = !menu;

        // o soldado em exibição só existe no menu
        if (EnemyAI.Showcase != null && EnemyAI.Showcase.gameObject.activeSelf != menu)
            EnemyAI.Showcase.gameObject.SetActive(menu);

        if (!menu) return;

        t += Time.unscaledDeltaTime;

        Vector3 target = FallbackTarget;
        if (EnemyAI.Showcase != null)
            target = EnemyAI.Showcase.transform.position + Vector3.up * 0.98f;

        // deriva frontal suave: câmara ligeiramente à esquerda para o soldado ficar
        // à direita do painel de categorias
        float angle = -0.30f + Mathf.Sin(t * 0.19f) * 0.16f;
        float radius = 5.0f;
        float height = 0.62f + Mathf.Sin(t * 0.33f) * 0.08f;

        Vector3 pos = target + new Vector3(Mathf.Sin(angle) * radius, height, -Mathf.Cos(angle) * radius);

        transform.position = Vector3.Lerp(transform.position, pos, 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime));
        Vector3 look = target - transform.position;
        if (look.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(look), 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));

        if (cam != null)
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 42f, Time.unscaledDeltaTime * 2f);
    }
}
