using System.Collections;
using System.Collections.Generic;
using JetBrains.Annotations;
using UnityEngine;
using UnityEngine.AI;

public class EnemyAttackState : EnemyIState
{
    private FSM fsm;
    private Parameter parameter;
    private float timer;
    public float attackWarpDistance = 0.5f;   // 攻击时希望与敌人保持的水平距离
    private Transform dynamicWarpTarget; 
    private bool attackStarted;
    private const float maxAttackStateTime = 5.5f;
    public string stateName = "";
    public string intervalName = "";
    public EnemyAttackState(FSM fsm)
    {
        this.fsm = fsm;
        parameter = fsm.parameter;

    }
    
    public void Enter()
    {

        if (fsm.weaponCollider != null)
            fsm.weaponCollider.isGuardBreak = false;

        fsm.useRootMotion = true;
        parameter.agent.isStopped = true;
        parameter.agent.ResetPath();
        parameter.agent.updatePosition = false;
        parameter.agent.updateRotation = false;
        parameter.animator.applyRootMotion = true;
        parameter.animator.SetFloat("move_X", 0);
        parameter.animator.SetFloat("move_Y", 0);


        parameter.animator.SetFloat("Speed", 0);
        GameObject dynTarget = new GameObject("DynamicWarpTarget");
        dynamicWarpTarget = dynTarget.transform;
        dynTarget.hideFlags = HideFlags.HideInHierarchy; 

        Rigidbody rb = fsm.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;
        attackStarted = false;

        timer = 0f;
        RotateTowardsPlayer();
        PlayRandomAttack();
    }

    public void Execute()
    {
        timer += Time.deltaTime;

        AnimatorStateInfo curInfo = parameter.animator.GetCurrentAnimatorStateInfo(0);
        bool inAttack = curInfo.IsTag("Attack");
        UpdateDynamicWarpTarget();

        if(curInfo.IsTag("Attack"))
        {
            UpdateDynamicWarpTarget();
        }

        if (inAttack)
            attackStarted = true;

        if (attackStarted && !inAttack && !parameter.animator.IsInTransition(0))
        {
            fsm.ChangeState(EnemyState.Chase);
            return;
        }

        if (inAttack && curInfo.normalizedTime >= 0.95f && !parameter.animator.IsInTransition(0))
        {
            fsm.ChangeState(EnemyState.Chase);
            return;
        }

        if (timer >= maxAttackStateTime)
        {
            fsm.ChangeState(EnemyState.Chase);
            return;
        }
    }


    public void Exit()
    {

        if (fsm.weaponCollider != null)
            fsm.weaponCollider.isGuardBreak = false;

        parameter.agent.enabled = true;
        fsm.useRootMotion = false;
        NavMeshHit hit;
        if (NavMesh.SamplePosition(fsm.transform.position, out hit, 2f, NavMesh.AllAreas))
        {
            fsm.transform.position = hit.position;
            parameter.agent.Warp(hit.position);
        }
        parameter.agent.updatePosition = true;
        parameter.agent.updateRotation = true;
        parameter.agent.isStopped = false;

        parameter.lastAttackTime = Time.time;
    }


    private void RotateTowardsPlayer()
    {
        if (parameter.playerTransform == null) return;
        Vector3 dir = parameter.playerTransform.position - fsm.transform.position;
        dir.y = 0;
        if (dir.magnitude > 0.1f)
            fsm.transform.rotation = Quaternion.LookRotation(dir);
    }

    private void PlayRandomAttack()
    {
        int attackIndex = Random.Range(1, fsm.attackway + 1); // 根据 attackway 决定攻击方式数量
        parameter.animator.SetInteger("AttackIndex", attackIndex);

        Vector3 enemyPos = parameter.playerTransform.position;
        Vector3 playerPos = fsm.transform.position;
        Vector3 dirFromEnemyToPlayer = playerPos - enemyPos; 
        if (dirFromEnemyToPlayer.magnitude < 0.001f)
            dirFromEnemyToPlayer= -parameter.playerTransform.forward; // 如果过于接近，使用玩家朝向的反方向
        dirFromEnemyToPlayer.Normalize();
        Vector3 targetPos = enemyPos + dirFromEnemyToPlayer * attackWarpDistance;

        dynamicWarpTarget.position = targetPos;


        switch (attackIndex)
        {
            case 1:
                stateName = "Attack01";
                intervalName = "Attack01_warp";
                break;

            case 2:
                stateName = "Attack02";
                intervalName = "Attack02_warp";
                break;
            case 3:
                stateName = "Attack03";
                intervalName = "Attack03_warp";
                break;
            case 4:
                stateName = "Attack04";
                intervalName = "Attack04_warp";
                break;
        }
        parameter.animator.SetTrigger("Attack");
        UpdateDynamicWarpTarget();

        parameter.animator.TriggerMotionWarp(stateName,0.2f,(intervalName, dynamicWarpTarget));
    }
    private void UpdateDynamicWarpTarget()
    {
        if (dynamicWarpTarget == null || parameter.playerTransform == null)
            return;

        Vector3 playerPos = parameter.playerTransform.position;
        Vector3 enemyPos = fsm.transform.position;

        Vector3 dirFromPlayerToEnemy = enemyPos - playerPos;
        dirFromPlayerToEnemy.y = 0f;

        if (dirFromPlayerToEnemy.sqrMagnitude < 0.001f)
            dirFromPlayerToEnemy = -parameter.playerTransform.forward;

        dirFromPlayerToEnemy.Normalize();

        Vector3 targetPos = playerPos + dirFromPlayerToEnemy * attackWarpDistance;
        targetPos.y = enemyPos.y;

        NavMeshHit hit;
        if (NavMesh.SamplePosition(targetPos, out hit, 1.5f, NavMesh.AllAreas))
        {
            targetPos = hit.position;
        }

        Vector3 lookDir = playerPos - targetPos;
        lookDir.y = 0f;

        if (lookDir.sqrMagnitude > 0.001f)
        {
            dynamicWarpTarget.SetPositionAndRotation(
                targetPos,
                Quaternion.LookRotation(lookDir)
            );
        }
        else
        {
            dynamicWarpTarget.position = targetPos;
        }
    }


}

   