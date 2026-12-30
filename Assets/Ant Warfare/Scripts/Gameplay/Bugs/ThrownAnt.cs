using UnityEngine;
using Ant.Navigation;
using System.Collections.Generic;

/// <summary>
/// Component which can be added to an ant to handle throwing it.
/// 
/// Temporarily disables normal ant behaviour, moves the ant in an arc towards a target, and applies damage to itself and nearby ants on impact.
/// </summary>
public class ThrownAnt : MonoBehaviour
{
    private Vector3 start;
    private Vector3 target;

    private float duration;
    private float elapsed;

    private float damage;
    private bool finished;

    private UnitInfo myInfo;
    private UnitMovement movement;

    private Collider col;
    private bool wasColliderEnabled;

    private GameObject impactParticleEffect;

    /// <summary>
    /// Initialise the thrown ant.
    /// </summary>
    /// <param name="targetPos">The target where the ant will be thrown to.</param>
    /// <param name="flightTime">The time the ant will spend in flight.</param>
    /// <param name="impactDamage">The damage the ant will deal to itself and others on impact.</param>
    public void Initialise(Vector3 targetPos, float flightTime, float impactDamage, GameObject impactParticleEffect, UnitInfo selfInfo)
    {
        myInfo = selfInfo;

        start = myInfo.transform.position;
        target = targetPos;
        duration = flightTime;
        damage = impactDamage;

        elapsed = 0f;
        finished = false;

        movement = GetComponent<UnitMovement>();
        col = GetComponent<Collider>();

        if (myInfo.antWorld != null)
        {
            myInfo.antWorld.StopMovement();
            myInfo.antWorld.Disable();
        }
        if (col != null)
        {
            wasColliderEnabled = col.enabled;
            col.enabled = false;    
        }

        this.impactParticleEffect = impactParticleEffect;
    }

    void Update()
    {
        if (finished) return;

        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);

        Vector3 pos = Vector3.Lerp(start, target, t);

        // Generate arc for height using sin curve.
        float height = 3f * Mathf.Sin(t * Mathf.PI);

        pos.z = 0;
        pos += Vector3.up * height;

        transform.position = pos;

        // Spin effect
        transform.Rotate(Vector3.forward, 720f * Time.deltaTime);

        if (t >= 1f)
        {
            Land();
        }
    }

    private void Land()
    {
        finished = true;

        // Ensure landing position is valid
        Vector3 landingPos = target;
        NavigationManager navigation = NavigationManager.Instance;

        if (navigation != null)
        {
            landingPos = navigation.FindClosestReachablePoint(target, start);
        }

        myInfo.transform.position = landingPos;

        if (impactParticleEffect != null)
        {
            Instantiate(impactParticleEffect, myInfo.transform.position, Quaternion.identity);
        }

        if (col != null) col.enabled = wasColliderEnabled;
        if (myInfo.antWorld != null) myInfo.antWorld.Enable();

        myInfo.health.UpdateHealth(damage);
        DamageAntsInRange(2f);

        GameObject camera = GameObject.FindWithTag("PlayerCamera");
        if (camera != null)
        {
            CameraFollow cam = camera.GetComponent<CameraFollow>();
            cam?.ShakeAtPosition(transform.position);
        }

        Destroy(this);
    }

    private void DamageAntsInRange(float damageRange)
    {
        List<UnitInfo> nearbyUnits = UnitManager.Instance.GetNearbyUnits(myInfo.transform.position);

        foreach (UnitInfo u in nearbyUnits)
        {
            if (u == myInfo) continue;

            float dist = Vector3.Distance(myInfo.transform.position, u.transform.position);
            if (dist <= damageRange)
            {
                u.health.UpdateHealth(damage / 2f);
            }
        }
    }
}
