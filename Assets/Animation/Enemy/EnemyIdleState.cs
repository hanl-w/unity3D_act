using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyIdleState : EnemyIState
{
    private FSM fsm;
    private Parameter parameter;

    private float idleTimer;
    public EnemyIdleState(FSM fsm)
    {
        this.fsm=fsm;
        this.parameter = fsm.parameter;
    }
    public void Enter()
    {
        // Implementation for entering idle state
        parameter.EnableAgentControl();
        parameter.agent.isStopped = true; // 停止移动
        parameter.animator.SetFloat("Speed", 0f); // 设置动画参数为待机
        idleTimer = 0f;
    }

    public void Execute()
    {
        // Implementation for executing idle state
        if (PlayerInChaseRange())
        {
            fsm.ChangeState(EnemyState.Chase);
            return;
        }

        idleTimer += Time.deltaTime;
        if (idleTimer >= parameter.idleTime)
        {
            fsm.ChangeState(EnemyState.Patrol);
        }
    }

    public void Exit()
    {
        // Implementation for exiting idle state
        idleTimer = 0f;
    }
    private bool PlayerInChaseRange()
    {
        if(parameter.playerTransform == null) return false;
        return Vector3.Distance(parameter.playerTransform.position, parameter.agent.transform.position) <= parameter.chaseRange;
    }

}
