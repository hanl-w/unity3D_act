using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Cinemachine;
using UnityEditor;
using TMPro;

public class PlayerController : MonoBehaviour
{
    private Animator animator;
    private CharacterController characterController;
    private PlayerInput playerInput;
    private InputAction IsRun;
    private InputAction defenseAction;  
    private Camera maincamera;
    public Transform lockTarget;
    private LayerMask enemyLayerMask;
    public CinemachineFreeLook freeLook;
    public WeaponCollider weaponCollider;
    public bool IsPlayerAttacking { get; private set; }


    private Vector2 move;
    private Vector3 moveDirection;
    private Vector3 jumpHorizontalVelocity;
    private bool IsGrounded;
    private bool jumpRequested;
    private bool isLockingOn;
    private bool isInJumpMomentum;
    private bool attack;
    private bool isDefending;
    private bool wasAttacking;
    private bool comboStarted;



    private float currentspeed;
    public float rotationvelocity;
    public float verticalVelocity;
    public float gravity = -15f;
    public float jumpHeight = 1.2f;
    private bool isLanding = false;
    private float landLockTimer = 0f;
    public float landLockDuration = 0.3f;
    public float lockRotationSpeed = 10f;
    private int comboStep = 0;                     // 当前连击段位（0=无，1~5）
    public float comboCatchTime = 0.1f; 
    private int lastComboInputStateHash;

    


    [Header("空中攻击")]
    public bool airAttackUnlocked = false;   
    public float airAttackMinHeight = 0.3f;  // 离地最小高度才能使用

    [Header("Motion Warp 动态定位")]
    public float attackWarpDistance = 0.2f;   // 攻击时希望与敌人保持的水平距离
    private Transform dynamicWarpTarget;      // 存活的动态目标点

    public float longPressThreshold = 0.3f; // 长按判定时间
    public InputAction AttackAction; // 攻击输入

    private bool attackHeld;
    private bool chargeStarted;
    private float attackPressStartTime;





    void Start()
    {
        playerInput = GetComponent<PlayerInput>();
        animator = GetComponent<Animator>();
        characterController = GetComponent<CharacterController>();
        enemyLayerMask = LayerMask.GetMask("Enemy");
        maincamera = Camera.main;
        if (playerInput != null)
            IsRun = playerInput.actions["Run"];
            defenseAction = playerInput.actions["Defense"];
            AttackAction = playerInput.actions["Attack"];
        if (freeLook == null)
            freeLook = FindObjectOfType<CinemachineFreeLook>();
        GameObject dynTarget = new GameObject("DynamicWarpTarget");
        dynamicWarpTarget = dynTarget.transform;
        DontDestroyOnLoad(dynTarget);
        dynTarget.hideFlags = HideFlags.HideInHierarchy;
    }

    void Update()
    {
        // 隐藏鼠标并锁定在屏幕中心
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (SkillUnlockManager.Instance != null)
            airAttackUnlocked = SkillUnlockManager.Instance.airGuardBreakUnlocked;


        if (isLockingOn && lockTarget == null)
            FreeLockTarget();

        PlayerDenfense(); 

        if (wasAttacking && !IsAttacking())
        {
            comboStep = 0;
            comboStarted = false;
            lastComboInputStateHash = 0;

            animator.SetInteger("ComboStep", 0);
            animator.ResetTrigger("NextCombo");
        }
      

        // 冲突处理
        if (attack && jumpRequested)
            jumpRequested = false;
                                 

  
        if (!IsAttacking() && !isDefending)
        {
            PlayerMove();
        }
        else
        {
            currentspeed = 0f;
            moveDirection = Vector3.zero;


            if (IsAttacking() && lockTarget != null)
                FaceLockTarget(lockRotationSpeed, false);
        }

        Jumping();
        PlayerAttack();   

       


        wasAttacking = IsAttacking();

        IsPlayerAttacking = IsAttacking();

        if(!AttackAction.IsPressed())attackPressStartTime=0f;

    }

    private void OnMove(InputValue value)
    {
        move = value.Get<Vector2>();
    }

    private void OnJump(InputValue value)
    {
        if (value.isPressed && !jumpRequested)
            jumpRequested = true;
    }

    private void OnLock(InputValue value)
    {
        if (value.isPressed)
        {
            if (lockTarget == null)
                FindlockTarget();
            else
                FreeLockTarget();
        }
    }

    public void OnAttack(InputValue value)
    {
        if (value.isPressed)
            attack = true;
    }


    private void PlayerMove()
    {
        float targetSpeed = move == Vector2.zero ? 0f : IsRun != null && IsRun.IsPressed() ? 2f : 1f;
        currentspeed = Mathf.Lerp(currentspeed, targetSpeed, Time.deltaTime * 10f);
        if (currentspeed < 0.01f) currentspeed = 0f;

        // 世界空间输入方向
        Vector3 camForward = maincamera.transform.forward;
        Vector3 camRight = maincamera.transform.right;
        camForward.y = 0f; camRight.y = 0f;
        camForward.Normalize(); camRight.Normalize();
        Vector3 worldMoveDir = (camForward * move.y + camRight * move.x).normalized;

        // 锁定状态
        if (isLockingOn && lockTarget != null)
        {
            Vector3 dirToEnemy = lockTarget.position - transform.position;
            dirToEnemy.y = 0f;
            if (dirToEnemy.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(dirToEnemy);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * lockRotationSpeed);
            }

            Vector3 localMove = transform.InverseTransformDirection(worldMoveDir)*currentspeed;

            animator.SetFloat("move_X", localMove.x, 0.15f, Time.deltaTime);
            animator.SetFloat("move_Y", localMove.z, 0.15f, Time.deltaTime);
            animator.SetFloat("Speed", currentspeed, 0.15f, Time.deltaTime);

            moveDirection = worldMoveDir;
            return;
        }


        if (worldMoveDir.sqrMagnitude > 0.01f && !isLanding)
        {
            float targetangle = Mathf.Atan2(worldMoveDir.x, worldMoveDir.z) * Mathf.Rad2Deg;
            float smoothangle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetangle, ref rotationvelocity, 0.1f);
            transform.rotation = Quaternion.Euler(0, smoothangle, 0);
        }

        animator.SetFloat("Speed", currentspeed, 0.15f, Time.deltaTime);
        moveDirection = worldMoveDir;
    }

    private void Jumping()
    {
        if(defenseAction.IsPressed())return;
        bool wasGrounded = IsGrounded;
        IsGrounded = Physics.OverlapSphere(transform.position, 0.15f, LayerMask.GetMask("Ground")).Length > 0;
        animator.SetBool("IsGrounded", IsGrounded);

        if (IsGrounded && !wasGrounded)
        {
            isInJumpMomentum = false; 
            isLanding = true; 
            landLockTimer = landLockDuration; 
            currentspeed = 0f;
        }
        if (isLanding) { landLockTimer -= Time.deltaTime; if (landLockTimer <= 0f) isLanding = false; }

        if (IsGrounded)
        {
            if (verticalVelocity < 0f) verticalVelocity = -2f;

            // 防御或攻击时立即丢弃跳跃请求
            if (jumpRequested && (IsAttacking() || animator.GetBool("Defense")))
                jumpRequested = false;

            if (jumpRequested)
            {
                animator.SetTrigger("Jump");
                verticalVelocity = Mathf.Sqrt(-2f * gravity * jumpHeight);
                jumpHorizontalVelocity = moveDirection * currentspeed * 2f;
                isInJumpMomentum = true; 
                isLanding = false; 
                jumpRequested = false;
            }
        }
        else
        {
            jumpRequested = false;
            verticalVelocity = Mathf.Max(verticalVelocity + gravity * Time.deltaTime, -53f);
        }

        bool blocked = IsAttacking() || isLanding || animator.GetBool("Defense");

        if (!IsGrounded)
        {
            Vector3 horizontalMove = blocked ? Vector3.zero : jumpHorizontalVelocity;
            characterController.Move((horizontalMove + Vector3.up * verticalVelocity) * Time.deltaTime);
        }
        else
        {
            characterController.Move(Vector3.up * verticalVelocity * Time.deltaTime);
        }

    }

    public void PlayerAttack()
    {
        if (PressDuration(AttackAction) > longPressThreshold)
        {
            if (!chargeStarted)
            {
                animator.SetTrigger("ChargeStart");
                chargeStarted=true;
            }

        }
        if (chargeStarted && !AttackAction.IsPressed())
        {
            animator.SetTrigger("ChargeRelease");
            chargeStarted=false; 
        }

        if (!attack) return;
        if (airAttackUnlocked && !IsGrounded && !isDefending)
        {
            // 需要一定高度
            if (transform.position.y> airAttackMinHeight)
            {
                // 触发空中破防攻击
                DoAirGuardBreakAttack();
                attack = false;
                return;
            }
        } 

        // 情况1：不在攻击中 → 开始第一击
        if (!IsAttacking() && IsGrounded && !isDefending && !jumpRequested)
        {
            comboStep = 1;
            comboStarted = true;
            lastComboInputStateHash = 0;

            animator.ResetTrigger("NextCombo");
            animator.SetInteger("ComboStep", comboStep);
            animator.SetTrigger("Attack");
            isInJumpMomentum = false;
            jumpHorizontalVelocity = Vector3.zero;
            moveDirection = Vector3.zero;
            currentspeed = 0f;
            
        }

        // 情况2：正在攻击中，且当前段位小于5，且动画播到后半段 → 接下一击
        else if (IsAttacking() && comboStep >= 1 && comboStep < 5)
        {
            AnimatorStateInfo curState = animator.GetCurrentAnimatorStateInfo(0);

            if (curState.IsTag("Attack") 
                && curState.normalizedTime >= comboCatchTime 
                && !animator.IsInTransition(0))
            {
                comboStep++;
                animator.SetInteger("ComboStep", comboStep);
                animator.SetTrigger("NextCombo");
                moveDirection = Vector3.zero;
                currentspeed = 0f;
            }
        }
        if (wasAttacking)
        {
            animator.SetFloat("move_X", 0);
            animator.SetFloat("move_Y", 0);
            animator.SetFloat("Speed", 0);
        }
  
        attack = false;
    }
    private void FaceLockTarget(float rotateSpeed, bool instant = false)
    {
        if (lockTarget == null) return;

        Health targetHealth = lockTarget.root.GetComponentInChildren<Health>();
        if (targetHealth != null && !targetHealth.IsAlive())
        {
            FreeLockTarget();
            return;
        }

        Vector3 dir = lockTarget.position - transform.position;
        dir.y = 0f;

        if (dir.sqrMagnitude < 0.001f) return;

        Quaternion targetRot = Quaternion.LookRotation(dir);

        transform.rotation = instant
            ? targetRot
            : Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * rotateSpeed);
    }



    private void DoAirGuardBreakAttack()
    {
        comboStep = 0;
        comboStarted = false;
        animator.SetInteger("ComboStep", 0); 
        animator.SetTrigger("AirAttack"); 
        if(!lockTarget){
            Transform transf=lockTarget.transform;
            transf.position += Vector3.back;
            animator.TriggerMotionWarp("Air_Attack",0.2f,("Attack03_warp", transf));
        }
        
        
        // 设置武器破防属性
        if (weaponCollider != null)
        {
            weaponCollider.isGuardBreak = true;
            weaponCollider.EnableCollider(); // 激活武器碰撞，可配合动画事件
        }


        isInJumpMomentum = false;
        jumpHorizontalVelocity = Vector3.zero;
        moveDirection = Vector3.zero;
        currentspeed = 0f;
    }

    // ---------- 状态辅助 ----------
    private bool IsAttacking()
    {
        AnimatorStateInfo cur = animator.GetCurrentAnimatorStateInfo(0);
        AnimatorStateInfo next = animator.GetNextAnimatorStateInfo(0);

        if (cur.IsTag("Attack") || next.IsTag("Attack"))
            return true;

        // 处于过渡中且来源是攻击，仍视作攻击中
        if (animator.IsInTransition(0))
        {
            AnimatorStateInfo prevState = animator.GetCurrentAnimatorStateInfo(0);
            if (prevState.IsTag("Attack")) return true;
        }

        return false;
    }

    private void FindlockTarget()
    {
        if (freeLook == null) return;
        Vector3 playerPos = freeLook.Follow.position;
        Collider[] colliders = Physics.OverlapSphere(playerPos, 20f, enemyLayerMask);
        float minDist = Mathf.Infinity;
        Transform nearest = null;

        foreach (var col in colliders)
        {
            Vector3 viewportPoint = maincamera.WorldToViewportPoint(col.transform.position);
            if (viewportPoint.z < 0f || viewportPoint.x < 0f || viewportPoint.x > 1f || viewportPoint.y < 0f || viewportPoint.y > 1f)
                continue;
            Vector2 screenCenter = new Vector2(0.5f, 0.5f);
            Vector2 screenPos = new Vector2(viewportPoint.x, viewportPoint.y);
            if (Vector2.Distance(screenPos, screenCenter) > 0.15f) continue;

            float worldDist = Vector3.SqrMagnitude(col.transform.position - playerPos);
            if (worldDist < minDist)
            {
                minDist = worldDist;
                nearest = col.transform;
            }
        }

        lockTarget = nearest;
        isLockingOn = lockTarget != null;
        animator.SetBool("isLockingOn", isLockingOn);
    }

    public void FreeLockTarget()
    {

        lockTarget = null;
        isLockingOn = false;
        animator.SetBool("isLockingOn", isLockingOn);
    }

    private void PlayerDenfense()
    {
        bool wantDefense = defenseAction != null && defenseAction.IsPressed();
        bool canDefense = IsGrounded && !isInJumpMomentum && !jumpRequested;
        bool newDefending = wantDefense && canDefense;

        // 中断攻击，立即转入防御
        if (newDefending && !isDefending && IsAttacking())
        {
            // 清除攻击请求
            attack = false;
            comboStep = 0;
            comboStarted = false;
            lastComboInputStateHash = 0;
            animator.SetInteger("ComboStep", 0);
            animator.ResetTrigger("Attack");
            animator.ResetTrigger("NextCombo");
            if (weaponCollider != null) weaponCollider.DisableCollider();
        }

        isDefending = newDefending;
        animator.SetBool("Defense", isDefending);
    }


    public void WeaponEnable()
    {
        weaponCollider?.EnableCollider();
    }

    public void WeaponDisable()
    {
        weaponCollider?.DisableCollider();
    }
    public void OnAirAttackEnd()
    {
        if (weaponCollider != null)
        {
            weaponCollider.isGuardBreak = false;
            weaponCollider.DisableCollider();
        }
    }

    private void OnAnimatorMove()
    {
        Vector3 rootDelta = animator.deltaPosition;
        rootDelta.y = 0f;

        Vector3 verticalDelta = Vector3.up * verticalVelocity * Time.deltaTime;

        characterController.Move(rootDelta + verticalDelta);
    }
    private void UpdateMoveAnimParams()
    {
        Vector3 camForward = maincamera.transform.forward;
        Vector3 camRight = maincamera.transform.right;
        camForward.y = 0f;
        camRight.y = 0f;
        camForward.Normalize();
        camRight.Normalize();

        Vector3 worldMoveDir = (camForward * move.y + camRight * move.x).normalized;

        if (isLockingOn && lockTarget != null)
        {
            Vector3 localMove = transform.InverseTransformDirection(worldMoveDir);

            animator.SetFloat("move_X", localMove.x , 0.12f, Time.deltaTime);
            animator.SetFloat("move_Y", localMove.z , 0.12f, Time.deltaTime);
            animator.SetFloat("Speed", currentspeed, 0.12f, Time.deltaTime);
        }
        else
        {
            animator.SetFloat("Speed", currentspeed, 0.12f, Time.deltaTime);
        }
    }

    public float PressDuration(InputAction action)
    {
        if (action == null) return 0f;
        if (action.WasPressedThisFrame())
        {
            attackPressStartTime=Time.time;
            return 0f;
        }
            
        if (action.IsPressed())
        {
            return Time.time-attackPressStartTime;
        }
            
        return 0f;
    }


}