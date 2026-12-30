using UnityEngine;

public class PlantAnimEvent : MonoBehaviour
{
	private PlantBase plant;

	public bool EventDisable;

	private void Start()
	{
        ResolvePlant();
    }

    private PlantBase ResolvePlant()
    {
        if (plant == null)
            plant = GetComponentInParent<PlantBase>();
        return plant;
	}

	public void WaitAnim()
	{
		if (!EventDisable)
		{
            PlantBase target = ResolvePlant();
            if (target != null)
                target.WaitAnim();
		}
	}

	public void SpecialEvent1()
	{
		if (!EventDisable)
		{
            PlantBase target = ResolvePlant();
            if (target != null)
                target.SpecialAnimEvent1();
		}
	}

	public void SpecialEvent2()
	{
		if (!EventDisable)
		{
            PlantBase target = ResolvePlant();
            if (target != null)
                target.SpecialAnimEvent2();
		}
	}

	public void SpecialEvent3()
	{
		if (!EventDisable)
		{
            PlantBase target = ResolvePlant();
            if (target != null)
                target.SpecialAnimEvent3();
		}
	}
}
