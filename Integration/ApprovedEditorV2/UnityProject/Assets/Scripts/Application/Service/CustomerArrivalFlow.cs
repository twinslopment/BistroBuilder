using System.Collections;
using UnityEngine;

public sealed class CustomerArrivalFlow : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField]
    private CustomerGroup customerGroup;

    [Header("Llegada provisional")]
    [SerializeField, Min(0f)]
    private float arrivalDelay = 2f;

    // Dos grupos que aparecen a la vez en el mismo punto (dos reservas a la misma hora) se cedian el paso para siempre y
    // tapaban la puerta el resto del servicio. Entran de uno en uno.
    private const float EntranceClearance = 0.9f;
    private const float MaximumEntranceWait = 12f;

    private Coroutine arrivalRoutine;

    private void Awake()
    {
        if (customerGroup == null)
            customerGroup = GetComponent<CustomerGroup>();
    }

    private void OnEnable()
    {
        if (customerGroup == null)
        {
            Debug.LogError(
                "CustomerArrivalFlow necesita una referencia a CustomerGroup.",
                this
            );

            enabled = false;
            return;
        }

        if (!BistroBuilderActiveServiceRuntimeLoadScope.IsRestoring)
        {
            arrivalRoutine = StartCoroutine(
                ArrivalRoutine()
            );
        }
    }

    private void OnDisable()
    {
        if (arrivalRoutine == null)
            return;

        StopCoroutine(arrivalRoutine);
        arrivalRoutine = null;
    }

    private IEnumerator ArrivalRoutine()
    {
        if (customerGroup.CurrentState !=
            CustomerGroupState.Entering)
        {
            arrivalRoutine = null;
            yield break;
        }

        if (arrivalDelay > 0f)
            yield return new WaitForSeconds(arrivalDelay);

        float waitUntil = Time.time + MaximumEntranceWait;
        while (Time.time < waitUntil && IsEntranceBusy())
            yield return new WaitForSeconds(0.1f);

        Debug.Log(
            $"Grupo {customerGroup.GroupId} ha llegado " +
            "y espera una mesa.",
            this
        );

        customerGroup.SetState(
            CustomerGroupState.WaitingForTable
        );

        arrivalRoutine = null;
    }

    private bool IsEntranceBusy()
    {
        foreach (CustomerMovementView other in FindObjectsByType<CustomerMovementView>(FindObjectsSortMode.None))
        {
            if (other.gameObject == gameObject || !other.IsMoving) continue;
            Vector3 offset = other.transform.position - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude < EntranceClearance * EntranceClearance) return true;
        }
        return false;
    }
}