using Sirenix.OdinInspector;
using UnityEngine;


public class SpellManager : MonoBehaviour
{
   public Transform myTransform;
   public SpellMain heal;
   public SpellMain dash;
   public SpellMain contactDamage;
   public SpellMain swordFire, swordIce, swordElectricity;
   public SpellMain explosionFire;
   public SpellMain riftOfReprisalBeam;
   public SpellMain improvedMagicLob, improvedMagicExplosion;
   [Title("Groups")] 
   public SpellGroup groupWalkTrail;
   public SpellGroup groupOrbitalShields;
   public SpellGroup groupOrbitalSwords;
   
}
