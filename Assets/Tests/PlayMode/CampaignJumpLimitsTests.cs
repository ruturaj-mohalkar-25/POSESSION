using System.Collections;
using System.Reflection;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Possession.Tests {
public sealed class CampaignJumpLimitsTests {
 private GameDifficulty savedDifficulty;
 [SetUp] public void SaveDifficulty(){savedDifficulty=CampaignDifficulty.Current;}
 [UnityTearDown] public IEnumerator Cleanup(){CampaignDifficulty.Select(savedDifficulty);Time.timeScale=1;var old=SceneManager.GetActiveScene();SceneManager.SetActiveScene(SceneManager.CreateScene("JumpLimitsCleanup"));yield return SceneManager.UnloadSceneAsync(old);EventBus.Clear();}
 [UnityTest] public IEnumerator FirstThreeStagesCannotJumpFromCrateOntoTheirLowestBoundaryWall(){
  CampaignDifficulty.Select(GameDifficulty.Easy); // the highest hop is the worst case
  foreach(var scene in CampaignLevels.SceneNames){
   EventBus.Clear();Time.timeScale=1;yield return SceneManager.LoadSceneAsync(scene);yield return null;
   foreach(var e in Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))e.enabled=false;
   foreach(var e in Object.FindObjectsByType<EnemyContactDamage>(FindObjectsSortMode.None))e.enabled=false;
   foreach(var e in Object.FindObjectsByType<FirebaseReporter>(FindObjectsSortMode.None))Object.DestroyImmediate(e.gameObject);
   foreach(var e in Object.FindObjectsByType<P5TimingTracker>(FindObjectsSortMode.None))e.PersistReports=false;
   var walls=Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Where(c=>!c.isTrigger&&c.bounds.size.y>=2.9f&&c.name.ToLowerInvariant().Contains("wall")&&c.GetComponentInParent<EnemyBase>()==null).ToArray();
   Assert.That(walls,Is.Not.Empty,scene);float height=walls.Min(c=>c.bounds.size.y);
   var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.transform.position=new Vector3(1000,-.5f,1000);floor.transform.localScale=new Vector3(20,1,20);
   var crate=new GameObject("Jump fixture crate");crate.transform.position=new Vector3(1000,0,1000);HidingCrate.Build(crate.transform);
   var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Wall_JumpFixture";wall.transform.position=new Vector3(1000,height*.5f,1001.8f);wall.transform.localScale=new Vector3(10,height,.4f);
   var spirit=Object.FindFirstObjectByType<SpiritController>();var body=spirit.GetComponent<Rigidbody>();var capsule=spirit.GetComponent<Collider>();
   spirit.RestoreAt(new Vector3(1000,crate.GetComponent<Collider>().bounds.max.y+capsule.bounds.extents.y+.03f,1000));
   var driver=spirit.gameObject.AddComponent<CampaignJumpInput>();driver.Spirit=spirit;
   yield return new WaitForSeconds(.3f);Assert.That(spirit.IsGrounded,Is.True,scene);
   float startFeet=capsule.bounds.min.y,peakFeet=startFeet;
   spirit.RequestJump();float approachAt=Time.time+.55f;
   while(Time.time<approachAt){peakFeet=Mathf.Max(peakFeet,capsule.bounds.min.y);yield return null;}
   Assert.That(peakFeet-startFeet,Is.InRange(1f,1.5f),scene+" cover hop must not provide another full-height jump.");
   bool stood=false;float until=Time.time+1.7f;
   while(Time.time<until){driver.Input=new Vector2(0,Mathf.Clamp((1001.8f-body.position.z)/(spirit.MoveSpeed*Time.fixedDeltaTime),-1,1));if(spirit.IsGrounded&&capsule.bounds.min.y>height-.1f)stood=true;yield return null;}
   driver.Input=Vector2.zero;
   Assert.That(stood,Is.False,scene+" must not land on boundary from crate.");
   Assert.That(body.position.z,Is.LessThan(1001.4f),scene+" must stay inside boundary.");
  }
 }
 [UnityTest] public IEnumerator EveryCampaignStageJumpsHigherOnEasyThanOnHard(){
  foreach(var scene in CampaignLevels.PlayableSceneNames){EventBus.Clear();Time.timeScale=1;yield return SceneManager.LoadSceneAsync(scene);yield return null;
   foreach(var e in Object.FindObjectsByType<EnemyContactDamage>(FindObjectsSortMode.None))e.enabled=false;
   var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.transform.position=new Vector3(1000,-.5f,1000);floor.transform.localScale=new Vector3(20,1,20);
   var spirit=Object.FindFirstObjectByType<SpiritController>();var collider=spirit.GetComponent<Collider>();
   float last=float.MaxValue;
   foreach(var level in new[]{GameDifficulty.Easy,GameDifficulty.Medium,GameDifficulty.Hard}){
    CampaignDifficulty.Select(level);
    spirit.RestoreAt(new Vector3(1000,collider.bounds.extents.y+.03f,1000));yield return new WaitForSeconds(.25f);
    float start=collider.bounds.min.y,peak=start;spirit.RequestJump();float until=Time.time+1.5f;
    while(Time.time<until){peak=Mathf.Max(peak,collider.bounds.min.y);yield return null;}
    float expected=spirit.JumpSpeed*spirit.JumpSpeed/(2*Mathf.Abs(Physics.gravity.y));
    Assert.That(peak-start,Is.InRange(expected-.25f,expected+.05f),scene+" "+level+" ground jump height.");
    Assert.That(peak-start,Is.LessThan(last),scene+" "+level+" must jump lower than the easier setting.");
    Assert.That(peak-start,Is.GreaterThan(2.4f),scene+" "+level+" must still clear a 2.28 m crate.");
    last=peak-start;
   }
  }
 }
 [UnityTest] public IEnumerator SpiritCanJumpFromFloorOntoTheActualHidingCrate(){
  CampaignDifficulty.Select(GameDifficulty.Hard); // the lowest jump must still reach the crate
  foreach(var scene in CampaignLevels.SceneNames){
   EventBus.Clear();Time.timeScale=1;yield return SceneManager.LoadSceneAsync(scene);yield return null;
   foreach(var e in Object.FindObjectsByType<EnemyContactDamage>(FindObjectsSortMode.None))e.enabled=false;
   var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.transform.position=new Vector3(1000,-.5f,1000);floor.transform.localScale=new Vector3(20,1,20);
   var crate=new GameObject("Jump fixture crate");crate.transform.position=new Vector3(1000,0,1000);HidingCrate.Build(crate.transform);
   var top=crate.GetComponent<Collider>().bounds.max.y;
   var spirit=Object.FindFirstObjectByType<SpiritController>();var body=spirit.GetComponent<Rigidbody>();var capsule=spirit.GetComponent<Collider>();
   spirit.RestoreAt(new Vector3(1000,capsule.bounds.extents.y+.03f,997));
   var driver=spirit.gameObject.AddComponent<CampaignJumpInput>();driver.Spirit=spirit;
   yield return new WaitForSeconds(.3f);Assert.That(spirit.IsGrounded,Is.True,scene);
   spirit.RequestJump();yield return new WaitForSeconds(.3f);
   float until=Time.time+1.7f;
   while(Time.time<until){driver.Input=new Vector2(0,Mathf.Clamp((1000-body.position.z)/(spirit.MoveSpeed*Time.fixedDeltaTime),-1,1));yield return null;}
   driver.Input=Vector2.zero;yield return new WaitForSeconds(.35f);
   Assert.That(spirit.IsGrounded,Is.True,scene);
   Assert.That(capsule.bounds.min.y,Is.EqualTo(top).Within(.12f),scene+" must allow the floor-to-cover escape jump.");
  }
 }
 [UnityTest] public IEnumerator SpiritCanJumpOntoTheHidingCrateWhilePressingAgainstIt(){
  CampaignDifficulty.Select(GameDifficulty.Hard);
  foreach(var scene in CampaignLevels.SceneNames){
   EventBus.Clear();Time.timeScale=1;yield return SceneManager.LoadSceneAsync(scene);yield return null;
   foreach(var e in Object.FindObjectsByType<EnemyContactDamage>(FindObjectsSortMode.None))e.enabled=false;
   var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.transform.position=new Vector3(1000,-.5f,1000);floor.transform.localScale=new Vector3(20,1,20);
   var crate=new GameObject("Jump fixture crate");crate.transform.position=new Vector3(1000,0,1000);HidingCrate.Build(crate.transform);
   var crateBounds=crate.GetComponent<Collider>().bounds;var top=crateBounds.max.y;
   var spirit=Object.FindFirstObjectByType<SpiritController>();var body=spirit.GetComponent<Rigidbody>();var capsule=spirit.GetComponent<Collider>();
   spirit.RestoreAt(new Vector3(1000,capsule.bounds.extents.y+.03f,crateBounds.min.z-capsule.bounds.extents.z-.02f));
   var driver=spirit.gameObject.AddComponent<CampaignJumpInput>();driver.Spirit=spirit;
   yield return new WaitForSeconds(.3f);Assert.That(spirit.IsGrounded,Is.True,scene);
   // Holding toward the crate from the first frame is what used to drag the jump down.
   driver.Input=new Vector2(0,1);spirit.RequestJump();yield return new WaitForSeconds(.3f);
   float until=Time.time+1.7f;
   while(Time.time<until){driver.Input=new Vector2(0,Mathf.Clamp((1000-body.position.z)/(spirit.MoveSpeed*Time.fixedDeltaTime),-1,1));yield return null;}
   driver.Input=Vector2.zero;yield return new WaitForSeconds(.35f);
   Assert.That(spirit.IsGrounded,Is.True,scene);
   Assert.That(capsule.bounds.min.y,Is.EqualTo(top).Within(.12f),scene+" must land on the crate when jumping while touching it.");
  }
 }
 [UnityTest] public IEnumerator TutorialKeepsItsExistingJump(){EventBus.Clear();Time.timeScale=1;yield return SceneManager.LoadSceneAsync(TutorialScene.Name);yield return null;Assert.That(Object.FindFirstObjectByType<SpiritController>().JumpSpeed,Is.EqualTo(8f));}
}
[DefaultExecutionOrder(-10000)] public sealed class CampaignJumpInput:MonoBehaviour {public SpiritController Spirit;public Vector2 Input;private void FixedUpdate()=>typeof(SpiritController).GetField("moveInput",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(Spirit,Input);}
}
