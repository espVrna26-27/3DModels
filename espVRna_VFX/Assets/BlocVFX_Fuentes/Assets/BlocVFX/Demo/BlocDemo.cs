using UnityEngine;

namespace BlocVFX
{
    // Toda la geometría y los controles pertenecen únicamente a esta escena de muestra.
    public sealed class BlocDemo : MonoBehaviour
    {
        public BlocEffect[] prefabs;
        public Material surface;
        public int startIndex = 1;
        static readonly string[] Labels = {
            "Fum", "Foc", "Explosió de gas", "Foc suau", "Foc intens", "Fum turbulent",
            "Foc molt intens", "Combustió", "Fum a l’escala", "Flames", "Raig d’aigua" };
        Camera cam;
        GameObject room, stairs;
        BlocEffect active, hose;
        int selected;
        float amount = 1;
        static readonly Vector3 Origin = new Vector3(0,.045f,.65f);
        GUIStyle badge, title, caption, button;
        readonly Color dark = new Color(.034f,.062f,.092f,.96f);
        readonly Color accent = new Color(1f,.624f,.25f);
        MaterialPropertyBlock block;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        void Start()
        {
            if (prefabs == null || prefabs.Length != Labels.Length || !surface)
            {
                Debug.LogError("Bloc VFX · Faltan recursos en la escena. Ejecuta Herramientas > Bloc VFX > Comprobar paquete.");
                enabled=false;
                return;
            }
            var eye = new GameObject("Càmera");
            cam = eye.AddComponent<Camera>();
            eye.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.124f,.178f,.225f);
            cam.allowHDR = true;
            cam.nearClipPlane = .045f;
            cam.farClipPlane = 70;
            var fill = new GameObject("Llum exterior").AddComponent<Light>();
            fill.type=LightType.Directional;
            fill.color=new Color(.79f,.88f,1);
            fill.intensity=.69f;
            fill.transform.rotation=Quaternion.Euler(46,-26,0);
            fill.shadows=LightShadows.None;
            block=new MaterialPropertyBlock();
            BuildRoom();
            BuildStairs();
            Select(Mathf.Clamp(startIndex,0,10));
        }

        GameObject Box(Transform root, string label, Vector3 pos, Vector3 dims, string hex, bool solid=true)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name=label;
            go.transform.SetParent(root,false);
            go.transform.localPosition=pos;
            go.transform.localScale=dims;
            go.GetComponent<Collider>().enabled=solid;
            var r=go.GetComponent<MeshRenderer>();
            r.sharedMaterial=surface;
            ColorUtility.TryParseHtmlString("#"+hex, out Color color);
            block.SetColor(BaseColor, QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color);
            r.SetPropertyBlock(block);
            return go;
        }

        void BuildRoom()
        {
            room=new GameObject("01_Pis");
            var r=room.transform;
            Box(r,"Paviment",new Vector3(0,-.09f,-1),new Vector3(7,.18f,9.2f),"605B56");
            Box(r,"Sostre",new Vector3(0,3.04f,-.7f),new Vector3(7,.18f,8.6f),"A29D92");
            Box(r,"Paret esquerra",new Vector3(-3.48f,1.48f,-.7f),new Vector3(.16f,3,8.6f),"8F999B");
            Box(r,"Paret dreta",new Vector3(3.48f,1.48f,-.7f),new Vector3(.16f,3,8.6f),"9E9B91");
            Box(r,"Paret del fons",new Vector3(.96f,1.48f,3.55f),new Vector3(5,3,.18f),"88847F");
            Box(r,"Paret del fons",new Vector3(-3.03f,1.48f,3.55f),new Vector3(.86f,3,.18f),"88847F");
            Box(r,"Llinda",new Vector3(-2.07f,2.60f,3.55f),new Vector3(1.1f,.72f,.18f),"88847F");
            Box(r,"Passadís",new Vector3(-2.1f,1.3f,5.15f),new Vector3(3,3,.25f),"282E34");
            foreach(float x in new[]{-2.61f,-1.54f})
                Box(r,"Marc",new Vector3(x,1.12f,3.4f),new Vector3(.09f,2.26f,.13f),"4C4138");
            Box(r,"Marc",new Vector3(-2.07f,2.24f,3.4f),new Vector3(1.17f,.09f,.13f),"4C4138");
            Box(r,"Sòcol",new Vector3(.96f,.065f,3.41f),new Vector3(4.98f,.13f,.08f),"514B44");
            for(int i=0;i<14;i++)
                Box(r,"Junta",new Vector3(-3.25f+i*.50f,.001f,-1),new Vector3(.006f,.002f,9.1f),"454241",false);
            Box(r,"Aparador",new Vector3(2.06f,.46f,3.04f),new Vector3(1.9f,.92f,.61f),"4E423A");
            Box(r,"Taulell",new Vector3(2.06f,.94f,3.04f),new Vector3(1.98f,.07f,.67f),"776551");
            for(int j=0;j<3;j++)
            {
                Box(r,"Porta",new Vector3(1.44f+.62f*j,.49f,2.72f),new Vector3(.60f,.80f,.04f),"6D5948");
                Box(r,"Tirador",new Vector3(1.44f+.62f*j,.79f,2.68f),new Vector3(.17f,.025f,.045f),"292B2D");
            }
            Box(r,"Bastidor",new Vector3(1.97f,1.89f,3.41f),new Vector3(1.32f,.92f,.06f),"3F3D38");
            Box(r,"Làmina",new Vector3(1.97f,1.89f,3.37f),new Vector3(1.22f,.82f,.02f),"4A6169",false);
            Box(r,"Sofà",new Vector3(-2.46f,.28f,.61f),new Vector3(1.04f,.48f,2.09f),"3E5155");
            Box(r,"Respatller",new Vector3(-2.90f,.71f,.61f),new Vector3(.24f,.74f,2.09f),"36494D");
            for(int i=0;i<2;i++)
                Box(r,"Braç",new Vector3(-2.46f,.58f,-.36f+1.94f*i),new Vector3(1.04f,.4f,.17f),"41565C");
        }

        void BuildStairs()
        {
            stairs=new GameObject("02_Escala");
            Transform r=stairs.transform;
            Box(r,"Replà baix",new Vector3(0,-.09f,-.96f),new Vector3(3.4f,.18f,2),"666763");
            Box(r,"Replà mitjà",new Vector3(0,1.41f,3.19f),new Vector3(3.4f,.18f,1.3f),"6F716F");
            Box(r,"Replà superior",new Vector3(.80f,2.91f,-.61f),new Vector3(1.6f,.18f,1.3f),"6F716F");
            Box(r,"Envà",new Vector3(-1.72f,2.7f,1),new Vector3(.18f,5.6f,6),"9A9D98");
            Box(r,"Paret de fons",new Vector3(0,2.7f,3.92f),new Vector3(3.6f,5.6f,.14f),"868F8E");
            Box(r,"Sostre",new Vector3(0,5.6f,.96f),new Vector3(3.6f,.18f,6),"A6A39C");
            for(int f=0;f<2;f++)
            {
                float dir=f==0 ? 1 : -1;
                float x=-dir*.8f;
                for(int i=0;i<9;i++)
                {
                    float y=1.5f*f+(i+1)/6f, z=f==0 ? .14f+i*.285f : 2.43f-i*.285f;
                    Box(r,"Esglaó",new Vector3(x,y-.105f,z),new Vector3(1.54f,.21f,.295f),"717473");
                    Box(r,"Vora",new Vector3(x,y+.002f,z-.115f*dir),new Vector3(1.5f,.007f,.035f),"C3BBA9",false);
                    if (i%2==0)
                        Box(r,"Barana",new Vector3(-dir*.065f,y+.44f,z),new Vector3(.035f,.90f,.035f),"242F32",false);
                }
                var rail=Box(r,"Passamà",new Vector3(-dir*.065f,1.5f*f+1.735f,1.28f),
                    new Vector3(.072f,.07f,2.86f),"2F3635",false);
                rail.transform.rotation=Quaternion.Euler(-dir*30.3f,0,0);
            }
        }

        void Select(int id)
        {
            if (active) { active.gameObject.SetActive(false); Destroy(active.gameObject); }
            if (hose) { hose.gameObject.SetActive(false); Destroy(hose.gameObject); }
            selected=id;
            amount=1;
            bool stair = id==8;
            room.SetActive(!stair);
            stairs.SetActive(stair);
            cam.transform.position=stair ? new Vector3(6.75f,3.58f,-3.69f) : new Vector3(1.04f,1.51f,-4.73f);
            cam.fieldOfView=stair ? 47 : 44;
            cam.transform.LookAt(stair ? new Vector3(0,2.26f,1.1f) : new Vector3(0,1.22f,.71f));
            Vector3 position=stair ? new Vector3(-.8f,.3f,-.22f) : Origin;
            if (id==2) position.y=1.23f;
            active=id==10 ? NewHose() : Instantiate(prefabs[id],position,Quaternion.identity);
        }

        BlocEffect NewHose()
        {
            Vector3 nozzle = new Vector3(1.32f,1.16f,-3.38f);
            Vector3 aim = Origin + Vector3.up*.63f - nozzle;
            return Instantiate(prefabs[10],nozzle,Quaternion.LookRotation(aim));
        }

        GUIStyle Style(int size, Color text, bool bold=false)
        {
            var s=new GUIStyle(GUI.skin.label);
            s.fontSize=size;
            s.normal.textColor=text;
            s.fontStyle=bold ? FontStyle.Bold : FontStyle.Normal;
            s.alignment=TextAnchor.MiddleLeft;
            return s;
        }

        void OnGUI()
        {
            if (!active) return;
            if (badge==null)
            {
                badge=Style(13,accent,true);
                title=Style(26,Color.white,true);
                caption=Style(13,new Color(.81f,.86f,.91f));
                button=Style(15,Color.white,true);
                button.alignment=TextAnchor.MiddleCenter;
            }
            Matrix4x4 old=GUI.matrix;
            float scale=Mathf.Min(Screen.width/1050f,Screen.height/610f);
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float bottom=Screen.height/scale-76;
            Panel(new Rect(22,22,341,106),dark);
            GUI.Label(new Rect(40,31,310,21),"BLOC   /   VFX      ·      "+(selected+1).ToString("00")+"  /  11",badge);
            GUI.Label(new Rect(40,51,310,38),Labels[selected],title);
            GUI.Label(new Rect(40,90,313,22),"Demostración visual sin validación física",caption);
            if (Btn(22,bottom,104,"Anterior")) Select((selected+10)%11);
            if (Btn(132,bottom,104,"Siguiente")) Select((selected+1)%11);
            if (Btn(242,bottom,104,"Reiniciar")) Select(selected);
            if (active.IsFire)
            {
                if (Btn(352,bottom,160,hose ? "Cerrar agua" : "Aplicar agua"))
                {
                    if (hose) { hose.StopEffect(); Destroy(hose.gameObject,1.55f); hose=null; }
                    else hose=NewHose();
                }
            }
            if (selected!=2)
            {
                Panel(new Rect(521,bottom,360,48),dark);
                GUI.Label(new Rect(534,bottom,147,48),"Intensidad   "+Mathf.RoundToInt(amount*100)+" %",caption);
                amount=GUI.HorizontalSlider(new Rect(692,bottom+17,168,24),amount,0,1.75f);
                active.SetIntensity(amount);
            }
            GUI.matrix=old;
        }
        void Panel(Rect r, Color c)
        {
            Color old=GUI.color;
            GUI.color=c;
            GUI.DrawTexture(r,Texture2D.whiteTexture);
            GUI.color=old;
        }
        bool Btn(float x, float y, float width, string label)
        {
            var r=new Rect(x,y,width,48);
            Panel(r,r.Contains(Event.current.mousePosition) ? new Color(.22f,.32f,.4f) : dark);
            return GUI.Button(r,label,button);
        }
    }
}
