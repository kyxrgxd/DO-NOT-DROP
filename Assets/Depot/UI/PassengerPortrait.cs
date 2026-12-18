using UnityEngine;

namespace Depot
{
    // One cached exposure per open dossier. Neither a persistent second camera nor a live shift.
    internal sealed class PassengerPortrait : System.IDisposable
    {
        public int Id { get; private set; } = -1;
        public RenderTexture Image { get; private set; }

        public void Show(int id)
        {
            if (Id == id && Image && Image.IsCreated()) return;
            Id = id;
            Image ??= new RenderTexture(560, 700, 24, RenderTextureFormat.ARGB32);
            var stage = new GameObject("Досье");
            var camera = stage.AddComponent<Camera>();
            camera.enabled = false;
            camera.targetTexture = Image;
            camera.backgroundColor = new Color(.035f, .09f, .105f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.fieldOfView = id switch
            {
                PassengerRules.Listener => 50,
                PassengerRules.Watchmaker or PassengerRules.Lamplighter => 46,
                PassengerRules.Operator => 49,
                PassengerRules.Diver => 52,
                PassengerRules.Projectionist => 48,
                _ => 44
            };
            camera.farClipPlane = 12;
            var center = new Vector3(300, 100, 300);
            var look = center + Vector3.up * PassengerRules.Height(id);
            camera.transform.position = look + new Vector3(.35f, -.21f, -2.36f);
            camera.transform.LookAt(look);
            LightAt(stage, look + new Vector3(-1, 1, -1.5f), new Color(1, .79f, .58f), 7);
            LightAt(stage, look + new Vector3(.74f, .4f, .77f), new Color(.18f, .76f, .79f), 6);
            Contract job = id switch
            {
                PassengerRules.Stowaway or PassengerRules.Operator => Contract.Call,
                PassengerRules.Orderly => Contract.Living,
                PassengerRules.Lamplighter => Contract.Return,
                PassengerRules.Diver => Contract.Harbour,
                PassengerRules.Projectionist => Contract.Cinema,
                _ => Contract.Baggage
            };
            int index = PassengerRules.Identity(job, 0) == id ? 0 : 1;
            using (var cast = Cast.Exhibit(stage.transform, camera, job, index))
            {
                cast.Pose(.02f, new Visitor { pos = center, yaw = 171 });
                camera.Render();
                camera.targetTexture = null;
            }
            stage.SetActive(false);
            Object.Destroy(stage);
        }

        static void LightAt(GameObject stage, Vector3 position, Color color, float power)
        {
            var lamp = new GameObject("Студия").AddComponent<Light>();
            lamp.transform.SetParent(stage.transform, false);
            lamp.transform.position = position;
            lamp.type = LightType.Point;
            lamp.range = 5;
            lamp.intensity = power;
            lamp.color = color;
        }

        public void Dispose()
        {
            if (!Image) return;
            Image.Release();
            Object.Destroy(Image);
            Image = null;
        }
    }
}
