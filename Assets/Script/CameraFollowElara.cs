using UnityEngine;

// Segue a Elara depois que a cutscene inicial termina, mas sem mostrar o
// outro andar: o Y da camera fica fixo no andar em que ela esta e o X segue
// a Elara dentro dos limites horizontais da casa.
[DefaultExecutionOrder(-200)]
public class CameraFollowElara : MonoBehaviour
{
    [Header("Alvo")]
    public Transform target;
    public CutsceneDespertar cutscene;

    [Header("Limites da camera (mundo)")]
    public float minX = -2.205f;
    public float maxX = -0.035f;
    public float upperFloorY = 5.20f;
    public float lowerFloorY = 3.00f;
    public float smoothTime = 0.22f;

    private bool _onUpperFloor = true;
    private Vector2 _velocity;

    public bool OnUpperFloor { get { return _onUpperFloor; } }

    private void LateUpdate()
    {
        if (target == null) return;

        // Durante a cutscene inicial a camera fica parada no Quarto.
        if (cutscene != null && !cutscene.Finished)
        {
            _velocity = Vector2.zero;
            return;
        }

        float targetX = Mathf.Clamp(target.position.x, minX, maxX);
        float targetY = _onUpperFloor ? upperFloorY : lowerFloorY;

        Vector3 pos = transform.position;
        pos.x = Mathf.SmoothDamp(pos.x, targetX, ref _velocity.x, smoothTime);
        pos.y = Mathf.SmoothDamp(pos.y, targetY, ref _velocity.y, smoothTime);
        transform.position = pos;
    }

    // Chamado pela transicao da escada ao trocar de andar.
    public void SetFloor(bool onUpperFloor, bool snap)
    {
        _onUpperFloor = onUpperFloor;
        if (!snap) return;

        _velocity = Vector2.zero;
        if (target == null) return;

        Vector3 pos = transform.position;
        pos.x = Mathf.Clamp(target.position.x, minX, maxX);
        pos.y = onUpperFloor ? upperFloorY : lowerFloorY;
        transform.position = pos;
    }
}
