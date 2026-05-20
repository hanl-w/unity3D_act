using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class EnemyPatrolState : EnemyIState
{
    private FSM fsm;
    private Parameter parameter;
    private Vector3 targetPosition;
    public EnemyPatrolState(FSM fsm)
    {
        this.fsm = fsm;
        this.parameter = fsm.parameter;
    }
    public void Enter()
    {
        // Implementation for entering patrol state
        parameter.EnableAgentControl();
        parameter.agent.isStopped = false; // 开始移动
        parameter.animator.SetFloat("Speed", parameter.moveSpeed); // 设置动画参数为巡逻
        SetRandomDestination();
    }

    public void Execute()
    {
        
        // Implementation for executing patrol state
        if (PlayerInChaseRange())
        {
            fsm.ChangeState(EnemyState.Chase);
            return;
        }

        if (!parameter.agent.pathPending && parameter.agent.remainingDistance <= parameter.agent.stoppingDistance)
        {
            fsm.ChangeState(EnemyState.Idle);
            return;
        }
        if(parameter.agent.pathStatus == NavMeshPathStatus.PathInvalid)
        {
            SetRandomDestination();
        }
    }

    public void Exit()
    {
        // Implementation for exiting patrol state
    }
    private void SetRandomDestination()
    {
        Vector3 randomPoint = GetRandomNavMeshPoint(parameter.startPosition, parameter.patrolRadius);
        if (randomPoint != Vector3.zero)
        {
            parameter.agent.SetDestination(randomPoint);
        }
        else
        {
            fsm.ChangeState(EnemyState.Idle); // 如果找不到有效点，返回待机状态
        }
    }
    private Vector3 GetRandomNavMeshPoint(Vector3 center, float radius)
    {
        for (int i = 0; i < 10; i++) // 尝试30次找到一个有效点
        {
            Vector2 randomCircle = Random.insideUnitCircle * radius;
            Vector3 randomPos = center + new Vector3(randomCircle.x, 0, randomCircle.y);
            NavMeshHit hit;
            if (NavMesh.SamplePosition(randomPos, out hit, 2.0f, NavMesh.AllAreas))
            {
                return hit.position;
            }
        }
        return Vector3.zero;   
    }
        private bool PlayerInChaseRange()
    {
        if(parameter.playerTransform == null) return false;
        return Vector3.Distance(parameter.playerTransform.position, parameter.agent.transform.position) <= parameter.chaseRange;
    }
}
