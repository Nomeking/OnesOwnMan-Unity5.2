using System.Collections;
using UnityEngine;

public class Zombie : MonoBehaviour
{
    [Header("Tutorial Dummy")]
    [SerializeField] private float flashDuration = 0.1f;
    [SerializeField] private int flashCount = 3;

    private SpriteRenderer sr;
    private bool isFlashing = false;

    private void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        gameObject.tag = "Enemy"; 

    }

    public void EnemyHit(float _damageDone, Vector2 _hitDirection, float _hitForce)
    {
        if (!isFlashing)
        {
            StartCoroutine(FlashOnHit());
        }
    }

    private IEnumerator FlashOnHit()
    {
        isFlashing = true;

        for (int i = 0; i < flashCount; i++)
        {
            sr.color = Color.red;
            yield return new WaitForSeconds(flashDuration);
            sr.color = Color.white;
            yield return new WaitForSeconds(flashDuration);
        }

        isFlashing = false;
    }
}