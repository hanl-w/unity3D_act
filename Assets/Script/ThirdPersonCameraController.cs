using UnityEngine;
using Cinemachine;

public class ThirdPersonCameraController : MonoBehaviour
{
    [Header("引用")]
    public PlayerController playerController;
    public CinemachineFreeLook freeLook;
    public CinemachineVirtualCamera lockVCam;                // 专用的锁定虚拟相机

    [Header("锁定相机设置")]
    public float distanceBehindPlayer = 5f;
    public float heightOffset = 1f;
    public float cameraSmoothSpeed = 15f;                    // 锁定状态下手动计算位置的平滑速度
    public float minFollowDistance = 2f;                     // 玩家与敌人最小距离

    private Camera mainCam;
    private CinemachineBrain brain;
    private Vector3 smoothCameraPosition;
    private Quaternion smoothCameraRotation;
    private bool wasLockingOn;

    private const int FreeLookPriority = 10;
    private const int LockPriority = 20;

    void Start()
    {
        if (playerController == null)
            playerController = FindObjectOfType<PlayerController>();

        if (freeLook == null)
            freeLook = GetComponent<CinemachineFreeLook>();
        if (lockVCam == null)
            lockVCam = GetComponent<CinemachineVirtualCamera>();

        mainCam = Camera.main;
        if (mainCam != null)
            brain = mainCam.GetComponent<CinemachineBrain>();

        // 初始化优先级
        if (freeLook != null) freeLook.Priority = FreeLookPriority;
        if (lockVCam != null) lockVCam.Priority = 0;

        // 平滑变量初始化为当前相机位置
        if (mainCam != null)
        {
            smoothCameraPosition = mainCam.transform.position;
            smoothCameraRotation = mainCam.transform.rotation;
        }
    }

    void LateUpdate()
    {
        if (playerController == null || mainCam == null) return;
        if (freeLook == null || lockVCam == null) return;

        bool isLocking = playerController.lockTarget != null;

        // 状态变化时调整优先级，让 Brain 自动混合
        if (isLocking && !wasLockingOn)
        {
            freeLook.Priority = 0;
            lockVCam.Priority = LockPriority;

            // 将平滑变量初始化为当前相机真实位置，保证混合起点正确
            smoothCameraPosition = mainCam.transform.position;
            smoothCameraRotation = mainCam.transform.rotation;
        }
        else if (!isLocking && wasLockingOn)
        {
            lockVCam.Priority = 0;
            freeLook.Priority = FreeLookPriority;
        }

        // 锁定状态下，每帧计算理想相机位置，并赋值给 lockVCam
        if (isLocking)
        {
            Transform player = playerController.transform;
            Transform enemy = playerController.lockTarget;

            Vector3 dirToEnemy = GetStableDir(player, enemy);
            Vector3 targetPos = player.position - dirToEnemy * distanceBehindPlayer + Vector3.up * heightOffset;
            Quaternion targetRot = Quaternion.LookRotation(enemy.position - targetPos);

            // 平滑移动目标位置，减少抖动（可选）
            smoothCameraPosition = Vector3.Lerp(smoothCameraPosition, targetPos, cameraSmoothSpeed * Time.deltaTime);
            smoothCameraRotation = Quaternion.Slerp(smoothCameraRotation, targetRot, cameraSmoothSpeed * Time.deltaTime);

            // 直接设置虚拟相机的 Transform，CinemachineCollider 会自动修正碰撞
            lockVCam.transform.position = smoothCameraPosition;
            lockVCam.transform.rotation = smoothCameraRotation;
        }

        wasLockingOn = isLocking;
    }

    private Vector3 GetStableDir(Transform player, Transform enemy)
    {
        Vector3 toEnemy = enemy.position - player.position;
        toEnemy.y = 0f;

        if (toEnemy.sqrMagnitude > minFollowDistance * minFollowDistance)
        {
            return toEnemy.normalized;
        }
        else
        {
            Vector3 fallback = player.forward;
            fallback.y = 0f;
            if (fallback.sqrMagnitude < 0.01f)
                fallback = Vector3.forward;
            return fallback.normalized;
        }
    }
}