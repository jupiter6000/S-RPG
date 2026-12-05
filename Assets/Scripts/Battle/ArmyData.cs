
using UnityEngine;

public enum ArmyFaction
{
    Player,
    Enemy
}

[CreateAssetMenu(
    fileName = "NewArmyData",
    menuName = "SRPG/Army Data"
)]
public class ArmyData : ScriptableObject
{
    [Header("Basic Information")]
    [SerializeField] private string armyName = "Infantry";

    [Header("Combat Stats")]
    [SerializeField] private int maxHP = 100;
    [SerializeField] private int attack = 20;
    [SerializeField] private int defense = 10;

    [Header("Movement")]
    [SerializeField] private int movementRange = 3;
    [SerializeField] private int attackRange = 1;

    [Header("Combat")]
    [SerializeField] private float attackInterval = 1.5f;

    public string ArmyName => armyName;
    public int MaxHP => maxHP;
    public int Attack => attack;
    public int Defense => defense;
    public int MovementRange => movementRange;
    public int AttackRange => attackRange;
    public float AttackInterval => attackInterval;
}
