using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FireBall : MonoBehaviour
{
    [SerializeField] float damage;
    [SerializeField] float hitForce;
    [SerializeField] float speed;
    [SerializeField] float lifetime = 1;

    void Start()
    {
        Destroy(gameObject, lifetime);
    }

    private void FixedUpdate()
    {
        transform.position += speed * transform.right;
    }

    private void OnTriggerEnter2D(Collider2D _other)
    {
        if (_other.tag == "Enemy")
        {
            Vector2 hitDirection = (_other.transform.position - transform.position).normalized;

            var enemy = _other.GetComponent<Enemy>();
            if (enemy != null)
            {
                enemy.EnemyHit(damage, hitDirection, -hitForce);
                Destroy(gameObject);
                return;
            }

            var skeleton = _other.GetComponent<Skeleton>();
            if (skeleton != null)
            {
                skeleton.EnemyHit(damage, hitDirection, -hitForce);
                Destroy(gameObject);
                return;
            }

            var mushroom = _other.GetComponent<Mushroom>();
            if (mushroom != null)
            {
                mushroom.EnemyHit(damage, hitDirection, -hitForce);
                Destroy(gameObject);
                return;
            }

            var flyingEye = _other.GetComponent<FlyingEye>();
            if (flyingEye != null)
            {
                flyingEye.EnemyHit(damage, hitDirection, -hitForce);
                Destroy(gameObject);
                return;
            }

            var zombie = _other.GetComponent<Zombie>();
            if (zombie != null)
            {
                zombie.EnemyHit(damage, hitDirection, -hitForce);
                Destroy(gameObject);
                return;
            }

            Debug.LogWarning($"FireBall hit object with Enemy tag but no Enemy component: {_other.name}");
        }
    }
}