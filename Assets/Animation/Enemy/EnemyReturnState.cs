using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyReturnState : EnemyIState
{
    private FSM fsm;
    private Parameter p;
    public EnemyReturnState(FSM fsm) { this.fsm = fsm; p = fsm.parameter; }

    public void Enter()
    {
        p.EnableAgentControl();
        p.agent.isStopped = false;
        p.animator.SetFloat("Speed", p.moveSpeed);
        p.agent.SetDestination(p.startPosition);
    }

    public void Execute()
    {
        // 如果回到起点附近，切回 Idle
        if (!p.agent.pathPending && p.agent.remainingDistance <= p.agent.stoppingDistance)
        {
            fsm.ChangeState(EnemyState.Idle);
            return;
        }

        // 回去的路上又发现玩家 → 重新追击
        if (p.playerTransform != null)
        {
            float dist = Vector3.Distance(fsm.transform.position, p.playerTransform.position);
            if (dist <= p.chaseRange)
            {
                fsm.ChangeState(EnemyState.Chase);
            }
        }
    }

    public void Exit() { }
}
