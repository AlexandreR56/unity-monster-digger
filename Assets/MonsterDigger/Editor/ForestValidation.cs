using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Brototo.Movement;
using MonsterDigger.Creatures;
using MonsterDigger.Exploration;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace MonsterDigger.Editor
{
    internal static partial class ForestAuthoring
    {
        public static void BakeAndValidate()
        {
            Install();
            ValidateLayout();
        }

        [MenuItem("Tools/Monster Digger/Validate Sylva layout")]
        public static void ValidateLayout()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty))
                throw new InvalidOperationException("Save edits before validating Sylva.");
            var setup=EditorSceneManager.GetSceneManagerSetup();
            var main=EditorSceneManager.OpenScene(Main);
            var desert=EditorSceneManager.OpenScene(NecropolisAuthoring.Path,OpenSceneMode.Additive);
            var forest=EditorSceneManager.OpenScene(Path,OpenSceneMode.Additive);
            try
            {
                var crossing=Find<CemeteryRoyalCrossing>(desert);
                using var props=new SerializedObject(crossing);
                var arrival=((Transform)props.FindProperty("arrivalAnchor").objectReferenceValue).position;
                var origin=((Transform)props.FindProperty("returnAnchor").objectReferenceValue).position;
                var bridge=(MeshCollider)props.FindProperty("bridgeSurface").objectReferenceValue;
                var gate=((Transform)props.FindProperty("royalGate").objectReferenceValue).Find("Gate Collision").gameObject;
                var stop=(GameObject)props.FindProperty("provisionalStop").objectReferenceValue;
                var area=Find<WolfForest>(forest);
                foreach (var filter in area.GetComponentsInChildren<MeshFilter>(true))
                    if (filter.sharedMesh == null)
                        throw new InvalidOperationException($"Missing forest mesh on {filter.name}");
                foreach (var renderer in area.GetComponentsInChildren<MeshRenderer>(true))
                    if (renderer.sharedMaterials.Any(material => material == null))
                        throw new InvalidOperationException($"Missing forest material on {renderer.name}");
                foreach (var (material, atlas) in new[] { ("Forest volumes", "woodland-volume"), ("Highland joinery", "woodland-kit") })
                    if (SwampAuthoring.Asset<Material>(Art + material + ".mat").GetTexture("_BaseMap") != SwampAuthoring.Asset<Texture2D>(Art + atlas + ".png"))
                        throw new InvalidOperationException($"Missing atlas {atlas} on {material}");
                var footing=area.GetComponent<MeshCollider>();
                var desertFloor=Find<Necropolis>(desert).GetComponent<MeshCollider>();
                var mesh=area.transform.Find("Walkable forest").GetComponent<MeshFilter>().sharedMesh;
                double surface=Zone02CompositionReview.Area(mesh);
                if (surface<7500 || surface>9000) throw new InvalidOperationException($"Unexpected forest area: {surface:F2} m²");
                if(props.FindProperty("destinationScene").stringValue!=Path || !EditorBuildSettings.scenes.Any(s=>s.enabled && s.path==Path && s.guid.ToString()==AssetDatabase.AssetPathToGUID(Path)))
                    throw new InvalidOperationException("Missing forest scene or destination.");
                if(props.FindProperty("requirement").enumValueIndex!=(int)CemeteryRoyalCrossing.Lock.Pharaoh)
                    throw new InvalidOperationException("Setek no longer guards the entrance.");
                Physics.SyncTransforms();
                for(int i=-1;i<=1;i++)
                {
                    Vector3 point=arrival+Vector3.right*(i*1.35f);
                    if(!footing.Raycast(new Ray(point+Vector3.up,Vector3.down),out var hit,2f)||Mathf.Abs(hit.point.y-point.y)>.05f)
                        throw new InvalidOperationException($"Unsupported forest arrival at {point} (anchor {arrival}).");
                }
                var capsule=Find<PlayerMovement>(main).GetComponent<CharacterController>();
                using var sectorData=new SerializedObject(Find<ArmySector>(main));
                var digData=sectorData.FindProperty("forestDigs");
                var digs=Enumerable.Range(0,digData.arraySize).Select(i=>digData.GetArrayElementAtIndex(i)).Select(d=>new ArmySector.Dig { position=d.FindPropertyRelative("position").vector3Value, part=(BodyPartDefinition)d.FindPropertyRelative("part").objectReferenceValue }).ToArray();
                if(digs.Length<6||digs.Any(d=>d.part==null||!area.excavationAreas.Any(rect=>rect.Contains(new Vector2(d.position.x,d.position.z)))))
                    throw new InvalidOperationException("Expected at least six digs, each with a part and valid forest soil.");
                using var exitConfig=new SerializedObject(Find<CemeteryRoyalCrossing>(forest));
                var exitDeck=(MeshCollider)exitConfig.FindProperty("bridgeSurface").objectReferenceValue;
                var exitGate=((Transform)exitConfig.FindProperty("royalGate").objectReferenceValue).Find("Gate Collision").gameObject;
                var barrier=(GameObject)exitConfig.FindProperty("provisionalStop").objectReferenceValue;
                if(!barrier.activeInHierarchy || exitConfig.FindProperty("requirement").enumValueIndex!=(int)CemeteryRoyalCrossing.Lock.Alpha ||
                    !string.IsNullOrEmpty(exitConfig.FindProperty("destinationScene").stringValue))
                    throw new InvalidOperationException("The moon crossing must end at a closed stop.");
                if(area.encounters.Count(e=>e.boss && "encounter/"+e.id==WolfForest.Victory)!=1||
                    area.encounters.Any(e=>e.parts.Length!=6||e.parts.Any(part=>part==null)))
                    throw new InvalidOperationException("Incomplete pack or missing alpha.");
                VerifyNavigation(false);
                VerifyNavigation(true);
                VerifyNavigation(true,true);
                if(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)
                    CaptureReview(main,arrival);
                Debug.Log($"[Sylva QA] PASS static gate: locked/open; three seam probes; bidirectional route; {area.encounters.Length} encounters, {digs.Length} excavations and 8 landmarks reachable. Ground {surface:F1} m².");

                void VerifyNavigation(bool unlocked,bool alpha=false)
                {
                    exitGate.SetActive(!alpha);
                    gate.SetActive(!unlocked);
                    stop.SetActive(!unlocked);
                    Physics.SyncTransforms();
                    var bounds=desertFloor.bounds;
                    bounds.Encapsulate(footing.bounds);
                    bounds.Encapsulate(bridge.bounds);
                    bounds.Encapsulate(exitDeck.bounds);
                    bounds.Expand(new Vector3(1f,9f,1f));
                    var sources=new List<NavMeshBuildSource>();
                    NavMeshBuilder.CollectSources(bounds,Physics.DefaultRaycastLayers,NavMeshCollectGeometry.PhysicsColliders,
                        1,new List<NavMeshBuildMarkup>(),sources);
                    sources.RemoveAll(s=>s.component is not Collider c||c.isTrigger||!c.enabled||c.attachedRigidbody!=null||
                        (!c.gameObject.scene.Equals(forest)&&!c.gameObject.scene.Equals(desert)));
                    foreach(var floor in new[]{bridge,desertFloor,footing,exitDeck})
                    {
                        sources.RemoveAll(s=>s.component==floor);
                        sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Mesh,area=0,
                            transform=floor.transform.localToWorldMatrix,sourceObject=floor.sharedMesh});
                    }
                    var settings=NavMesh.GetSettingsByIndex(0);
                    settings.agentRadius=capsule.radius+capsule.skinWidth+.06f;
                    settings.agentHeight=capsule.height;
                    settings.agentClimb=0f;
                    settings.overrideVoxelSize=true;
                    settings.voxelSize=.1f;
                    settings.maxJobWorkers=2;
                    var nav=NavMeshBuilder.BuildNavMeshData(settings,sources,bounds,Vector3.zero,Quaternion.identity);
                    var handle=NavMesh.AddNavMeshData(nav);
                    var moonLink=alpha?CemeteryRoyalCrossing.LinkPortal(exitGate.transform.parent,settings.agentTypeID):default;
                    var link=unlocked?CemeteryRoyalCrossing.LinkPortal(gate.transform.parent,settings.agentTypeID):default;
                    try
                    {
                        var landing=arrival+Vector3.forward*3f;
                        Check(origin,landing,unlocked);
                        Check(At(new(0,102),arrival),At(new(0,109),arrival),alpha);
                        if(alpha)return;
                        if(!unlocked)return;
                        Check(landing,origin,true);
                        // One triangulation for both floors. Count each polygon once, excluding detached islands and bridges.
                        var triangles=NavMesh.CalculateTriangulation();
                        double Accessible(MeshCollider deck,Vector3 start)
                        {
                            var route=new NavMeshPath();
                            double result=0;
                            if(!NavMesh.SamplePosition(start,out var source,.7f,1)) throw new InvalidOperationException("No start.");
                            for(int i=0;i<triangles.indices.Length;i+=3)
                            {
                                Vector3 a=triangles.vertices[triangles.indices[i]], b=triangles.vertices[triangles.indices[i+1]], c=triangles.vertices[triangles.indices[i+2]];
                                var center=(a+b+c)/3;
                                if(deck.Raycast(new Ray(center+Vector3.up,Vector3.down),out _,2) &&
                                   NavMesh.CalculatePath(source.position,center,1,route) && route.status==NavMeshPathStatus.PathComplete)
                                    result+=Math.Abs(Vector3.Cross(b-a,c-a).y)*.5;
                            }
                            return result;
                        }
                        double a4=Accessible(desertFloor,origin), a5=Accessible(footing,landing);
                        Debug.Log($"[Sylva QA] A4={a4:F2}, A5={a5:F2}, ratio={a5/a4:F3}");
                        if(Math.Abs(a5/a4-4)>.4) throw new InvalidOperationException("Navigable area outside tolerance.");

                        foreach(var e in area.encounters) Check(landing,e.position,true);
                        var routeFilter=new NavMeshQueryFilter{agentTypeID=settings.agentTypeID,areaMask=1};
                        var itinerary=new NavMeshPath();
                        float Length(Vector3 a,Vector3 b)
                        {
                            if(!NavMesh.SamplePosition(a,out var start,1.3f,routeFilter) ||
                               !NavMesh.SamplePosition(b,out var end,1.3f,routeFilter) ||
                               !NavMesh.CalculatePath(start.position,end.position,routeFilter,itinerary) ||
                               itinerary.status!=NavMeshPathStatus.PathComplete)
                                throw new InvalidOperationException($"Broken trail from {a} to {b}");
                            float distance=0;
                            Vector3[] corners=itinerary.corners;
                            for(int i=1;i<corners.Length;i++)distance+=Vector3.Distance(corners[i-1],corners[i]);
                            return distance;
                        }
                        for(int trail=0;trail<Tracks.Length;trail++)
                        {
                            float length=0;
                            var points=Tracks[trail];
                            // Measure up to the closed gate. The open bridge is exercised in the alpha pass.
                            Vector3 Endpoint(int n)=>At(trail==0 && n==points.Length-1?new Vector2(0,103):points[n],arrival);
                            for(int i=1;i<points.Length;i++)length+=Length(Endpoint(i-1),Endpoint(i));
                            Debug.Log($"[Sylva QA] Trail {trail} length {length:F1} m");
                        }
                        Debug.Log($"[Sylva QA] Alpha return {Length(At(new(2,91),arrival),landing):F1} m");
                        var signs=area.tallScenery.Cast<Transform>().Where(n=>n.name.StartsWith("Trail to ")).ToArray();
                        if(signs.Length!=Directions.Length) throw new InvalidOperationException("Unexpected sign count.");
                        foreach(var (x,z,mark,trail,step,delta) in Directions)
                        {
                            var sign=signs.Single(n=>Vector3.Distance(n.position,At(new(x,z),arrival))<.01f);
                            var bearing=sign.Find("Bearing");
                            var expected=At(Tracks[trail][step+delta],arrival)-At(Tracks[trail][step],arrival);
                            if(sign.name!="Trail to "+mark || !bearing || bearing.localToWorldMatrix.determinant<=0 ||
                               Vector3.Angle(bearing.right,expected)>1 ||
                               sign.Find("Inlay")?.GetComponent<MeshFilter>()?.sharedMesh?.name!="Trail emblem "+mark)
                                throw new InvalidOperationException($"Incorrect sign for {mark} at {sign.position}");
                        }
                        foreach(var d in digs) Check(landing,d.position,true);
                        foreach(var p in new[]{new Vector2(1,24),new Vector2(-30,43),new Vector2(26,36),new Vector2(2,90),new Vector2(-32,40.5f),new Vector2(31,63),new Vector2(-39,65),new Vector2(35,66)})
                            Check(landing,At(p,arrival),true);
                    }
                    finally
                    {
                        if(NavMesh.IsLinkValid(moonLink))NavMesh.RemoveLink(moonLink);
                        if(NavMesh.IsLinkValid(link)) NavMesh.RemoveLink(link);
                        handle.Remove(); Object.DestroyImmediate(nav);
                    }
                    void Check(Vector3 from,Vector3 to,bool expected)
                    {
                        var filter=new NavMeshQueryFilter{agentTypeID=settings.agentTypeID,areaMask=1};
                        var route=new NavMeshPath();
                        bool reaches=NavMesh.SamplePosition(from,out var a,.70f,filter)&&
                            NavMesh.SamplePosition(to,out var b,.70f,filter)&&
                            NavMesh.CalculatePath(a.position,b.position,filter,route)&&route.status==NavMeshPathStatus.PathComplete;
                        if(reaches!=expected)throw new InvalidOperationException($"Sylva path {from} -> {to}: expected {expected}, got {reaches}.");
                    }
                }
            }
            finally
            {
                EditorSceneManager.OpenScene(Main);
                if(setup.Length>0&&setup.All(s=>!string.IsNullOrEmpty(s.path))) EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        private static void CaptureReview(Scene main,Vector3 arrival)
        {
            var follow=Find<PlayerCameraFollow>(main);
            using var cameraData=new SerializedObject(follow);
            var offset=cameraData.FindProperty("offset").vector3Value;
            var target=(Transform)cameraData.FindProperty("target").objectReferenceValue;
            var original=target.position;
            Camera cam=Object.Instantiate(follow.GetComponent<Camera>());
            cam.enabled=false;
            cam.GetComponent<PlayerCameraFollow>().enabled=false;
            var listener=cam.GetComponent<AudioListener>();
            if(listener!=null)listener.enabled=false;
            var folder=System.IO.Path.Combine("Temp-agent","Sylva");
            Directory.CreateDirectory(folder);
            try
            {
                foreach(var (name,p) in new (string,Vector2)[]{
                    ("01-arrival",new(0,14)),("02-fork",new(.5f,22)),("03-cabin",new(-31,41)),
                    ("04-den",new(35,65)),("05-arena",new(2,92)),("07-camp",new(27,29)),("08-grove",new(31,47)),("09-gate",new(0,102)),("10-Khepra",new(0,-14)),("06-ford",new(-24,59))})
                {
                    var point=At(p,arrival);
                    target.position=point;
                    cam.transform.SetPositionAndRotation(point+offset,follow.transform.rotation);
                    WriteFrame(name,540,960);
                }
                cam.usePhysicalProperties=false;cam.orthographic=true;cam.orthographicSize=59f;
                cam.farClipPlane=180f;cam.layerCullDistances=new float[32];cam.useOcclusionCulling=false;
                cam.ResetProjectionMatrix();cam.ResetCullingMatrix();
                cam.transform.SetPositionAndRotation(arrival+new Vector3(0,100,54),Quaternion.Euler(90,0,0));
                WriteFrame("00-overview",1024,1060);
            }
            finally {target.position=original;Object.DestroyImmediate(cam.gameObject);}
            void WriteFrame(string file,int width,int height)
            {
                var active=RenderTexture.active;
                var buffer=RenderTexture.GetTemporary(width,height,24);
                var shot=new Texture2D(width,height,TextureFormat.RGB24,false);
                try
                {
                    cam.targetTexture=buffer;cam.aspect=width/(float)height;cam.Render();
                    RenderTexture.active=buffer;shot.ReadPixels(new Rect(0,0,width,height),0,0);
                    File.WriteAllBytes(System.IO.Path.Combine(folder,file+".jpg"),shot.EncodeToJPG(90));
                }
                finally
                {
                    cam.targetTexture=null;RenderTexture.active=active;
                    RenderTexture.ReleaseTemporary(buffer);Object.DestroyImmediate(shot);
                }
            }
        }
    }
}
