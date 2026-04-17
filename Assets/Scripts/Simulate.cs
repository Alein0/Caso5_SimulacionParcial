using System.Collections.Generic;
using UnityEngine;

public class Simulate : MonoBehaviour
{
    [Header("Timing")]
    public float secondsPerIteration = 0.02f; //tiempo de actualizacion de la simulacion
    private float timer = 0f; //reloj para controlar las iteraciones

    [Header("Entities")]
    public List<Crewmate> crewmates = new List<Crewmate>();
    public List<Traitor> traitors = new List<Traitor>();
    public List<TaskStation> taskStations = new List<TaskStation>();


    void Start()
    {
        crewmates = new List<Crewmate>(FindObjectsByType<Crewmate>(FindObjectsSortMode.InstanceID)); //busca todos los objetos de cada tipo en la escena y los agrega a la lista
        traitors = new List<Traitor>(FindObjectsByType<Traitor>(FindObjectsSortMode.InstanceID));
        taskStations = new List<TaskStation>(FindObjectsByType<TaskStation>(FindObjectsSortMode.InstanceID));

        Debug.Log($"[Simulate] Econtró {crewmates.Count} Tripulantes, " +
                  $"{traitors.Count} Traidores, " +
                  $"{taskStations.Count} Tareas.");
    }


    void Update()
    {
        timer += Time.deltaTime;// Suma el tiempo que pasó desde el último frame
        if (timer >= secondsPerIteration)
        {
            timer = 0f;
            RunSimulationStep();
        }
    }

    void RunSimulationStep()
    {
        float h = secondsPerIteration;

        // 1. Simulación estacion de tareas (cooldown tick) los actualiza
        foreach (TaskStation ts in taskStations)
        {
            if (ts != null) ts.Simulate(h);
        }

        // 2. Simulación compañeros actualiza
        foreach (Crewmate c in crewmates)
        {
            if (c != null && c.isAlive) c.Simulate(h);
        }

        // 3. Simulación traidores actualiza
        foreach (Traitor t in traitors)
        {
            if (t != null && t.isAlive) t.Simulate(h);
        }

        // 4. limpiar objetos destruidos 
        crewmates.RemoveAll(c => c == null);
        traitors.RemoveAll(t => t == null);
    }
}