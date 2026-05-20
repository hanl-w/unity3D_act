using System.Collections.Generic;
using UnityEngine;

public class WeaponCollider : MonoBehaviour
{
    public int damage = 10;
    public GameObject owner;
    public bool isGuardBreak = false;
    public GameObject sparkEffectPrefab;

    private Collider weaponCollider;
    private readonly HashSet<GameObject> hitTargets = new HashSet<GameObject>();

    private void Awake()
    {
        weaponCollider = GetComponent<Collider>();
        if (weaponCollider != null)
        {
            weaponCollider.enabled = false;
            weaponCollider.isTrigger = true;
        }

        owner = transform.root.gameObject;
    }

    public void EnableCollider()
    {
        if (weaponCollider == null) return;

        weaponCollider.enabled = true;
        hitTargets.Clear();
    }

    public void DisableCollider()
    {
        if (weaponCollider != null)
            weaponCollider.enabled = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject == owner || other.transform.IsChildOf(owner.transform))
            return;

        Transform otherRoot = other.transform.root;
        GameObject targetRoot = otherRoot.gameObject;
        if (hitTargets.Contains(targetRoot))
            return;

        Health targetHealth = otherRoot.GetComponentInChildren<Health>();
        Animator targetAnim = otherRoot.GetComponentInChildren<Animator>();
        if (targetHealth == null) return;

        bool targetBlocking = false;
        if (targetAnim != null)
        {
            bool paramDefense = targetAnim.GetBool("Defense");
            AnimatorStateInfo curState = targetAnim.GetCurrentAnimatorStateInfo(0);
            AnimatorStateInfo nextState = targetAnim.GetNextAnimatorStateInfo(0);

            targetBlocking = paramDefense 
                && (curState.IsTag("Defense") || nextState.IsTag("Defense"));

        }

       if (targetBlocking)
        {
            if (isGuardBreak)
            {
                targetHealth.TakeDamage(damage);

                if (targetAnim != null)
                {
                    targetAnim.ResetTrigger("DefenseHit");
                    targetAnim.ResetTrigger("GuardBreak");
                    targetAnim.SetBool("Defense", false);
                    targetAnim.SetTrigger("GuardBreak");
                }

                Debug.Log($"{owner.name} guard broke {otherRoot.name}.");
            }
            else
            {
                if (targetAnim != null)
                {
                    targetAnim.ResetTrigger("GuardBreak");
                    targetAnim.ResetTrigger("DefenseHit");
                    targetAnim.SetTrigger("DefenseHit");
                }

                if (sparkEffectPrefab != null)
                {
                    Vector3 contactPoint = other.ClosestPoint(transform.position);
                    Instantiate(sparkEffectPrefab, contactPoint, Quaternion.identity);
                }

                Debug.Log($"{otherRoot.name} blocked {owner.name}'s attack.");
            }
        }
        else
        {
            if (targetAnim != null)
            {
                targetAnim.ResetTrigger("GuardBreak");
                targetAnim.ResetTrigger("DefenseHit");
            }

            targetHealth.TakeDamage(damage);

            Debug.Log($"{owner.name} dealt {damage} damage to {otherRoot.name}.");
        }


        hitTargets.Add(targetRoot);
    }
}
