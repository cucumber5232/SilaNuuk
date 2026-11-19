using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Base di tutto cio' con cui il pescatore interagisce con il tasto E: rifiuti, cassonetti, cose da pulire.
/// Ogni oggetto si iscrive in un elenco; PlayerInteractor sceglie il piu' vicino a portata di mano.
/// </summary>
public abstract class Interactable : MonoBehaviour
{
    public static readonly List<Interactable> All = new List<Interactable>();

    [Tooltip("Distanza orizzontale massima dal giocatore (unita')")]
    public float reach = 1.0f;
    [Tooltip("Altezza a cui compare il suggerimento, sopra il punto d'appoggio")]
    public float promptHeight = 0.9f;

    /// <summary>true = il tasto va tenuto premuto (strofinare), false = basta premerlo.</summary>
    public virtual bool Hold { get { return false; } }
    /// <summary>true = l'oggetto e' a terra: il pescatore si china.</summary>
    public virtual bool Low { get { return false; } }
    /// <summary>false = il suggerimento e' solo un'indicazione (niente tasto E da premere).</summary>
    public virtual bool ShowKey { get { return true; } }
    /// <summary>Avanzamento da 0 a 1 mostrato sotto il suggerimento; negativo = nessuna barra.</summary>
    public virtual float Progress01 { get { return -1f; } }
    public virtual Vector3 PromptPosition { get { return transform.position + Vector3.up * promptHeight; } }

    public abstract bool Available(PlayerInteractor who);
    public abstract string Prompt(PlayerInteractor who);
    public virtual void Use(PlayerInteractor who) { }
    public virtual void Work(PlayerInteractor who, float deltaTime) { }

    protected virtual void OnEnable()
    {
        if (!All.Contains(this)) All.Add(this);
    }

    protected virtual void OnDisable()
    {
        All.Remove(this);
    }
}
