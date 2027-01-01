using UnityEngine;
using static Dawn.ModelFactory;

namespace Dawn
{
    /// <summary>초상화와 같은 실루엣을 만드는 투구, 흉갑, 견갑. 기존 공격 관절을 그대로 쓴다.</summary>
    internal static class SovereignArmor
    {
        internal static void Dress(CharacterModel m, EnemyKind kind)
        {
            var (steel, trim, fire) = kind switch
            {
                EnemyKind.Gardener => ("#143D3A", "#E9D4A6", "#48FFB2"),
                EnemyKind.Colossus => ("#352B2B", "#EDAC47", "#FF6717"),
                EnemyKind.FrostWitch => ("#203469", "#BBDFFF", "#4BDFFF"),
                EnemyKind.Bellkeeper => ("#244042", "#D8A562", "#DF74FF"),
                EnemyKind.Lantern => ("#112E29", "#9F957B", "#BCFF45"),
                _ => ("#25192D", "#F1AD54", "#FF3223")
            };
            Color shell = Rgb(steel), edge = Rgb(trim, 0.08f), eye = Rgb(fire, 2.15f);
            Color black = Rgb("#090B16");
            bool giant = kind == EnemyKind.Colossus, frost = kind == EnemyKind.FrostWitch;
            bool stag = kind == EnemyKind.Gardener, hood = kind == EnemyKind.Lantern, bell = kind == EnemyKind.Bellkeeper;
            var helm = new MeshKit(918) { Variation = 0.035f };
            m.Head = m.Pivot("Visor", m.Body, new Vector3(0, giant ? 2.28f : 2.16f, giant ? 0.41f : 0.19f));
            helm.Lathe(new[] { new Vector2(0.19f,-0.37f), new Vector2(0.41f,-0.05f),
                new Vector2(0.43f,0.21f), new Vector2(0.28f,0.47f), new Vector2(0.09f,0.54f) }, 10, black, 0, shell);

            if (bell)
            {
                helm.Lathe(new[] { new Vector2(0.62f,0.11f), new Vector2(0.49f,0.22f),
                    new Vector2(0.4f,0.56f), new Vector2(0.12f,0.78f) }, 16, shell);
                helm.Lathe(new[] { new Vector2(0.63f,0.10f), new Vector2(0.61f,0.15f) }, 16, edge);
                for (int i = 0; i < 8; i++)
                {
                    var p = Quaternion.Euler(0, i * 45, 0) * new Vector3(0,0.48f,0.36f);
                    helm.At(p).Lathe(new[] { new Vector2(0.09f,-0.19f), new Vector2(0.075f,0.24f) }, 6, shell, 0, edge);
                    helm.At(p+Vector3.up*0.24f).Crystal(0.11f, i%2==0 ? 0.36f : 0.22f, 0.04f, 6, edge);
                }
                helm.At(Vector3.up*0.85f).Torus(0.17f,0.04f,16,edge);
            }
            if (hood)
            {
                helm.At(Vector3.back*0.08f).Lathe(new[] { new Vector2(0.63f,-0.29f), new Vector2(0.54f,0.25f),
                    new Vector2(0.27f,0.66f), new Vector2(0.04f,0.94f) }, 9, shell);
                helm.At(new Vector3(0,0.03f,0.34f)).Rock(new Vector3(0.4f,0.39f,0.2f),black,0.01f,10);
            }
            if (frost || kind == EnemyKind.Boss)
            {
                for (int i=-2; i<=2; i++)
                    helm.At(new Vector3(i*0.16f,0.31f,0.24f-Mathf.Abs(i)*0.065f),new Vector3(-12,0,-18*i))
                        .Crystal(frost ? 0.14f : 0.076f,0.94f-Mathf.Abs(i)*0.22f,0.18f,5,edge,
                            frost ? Rgb(i % 2 == 0 ? "#5399D2" : "#97CBEE", 0.16f) : shell);
                if (!frost)
                {
                    helm.At(new Vector3(0,0.49f,0.37f)).Torus(0.16f,0.033f,20,edge);
                    helm.At(new Vector3(0,0.49f,0.37f)).Rock(new Vector3(0.15f,0.15f,0.07f),black,0,10);
                }
            }

            var coat = new MeshKit(919) { Variation = 0.035f };
            foreach (int s in new[] {-1,1})
            {
                Vector3 P(float x, float y, float z) => new Vector3(s*x,y,z);
                float z = hood ? 0.57f : 0.46f;
                Vector3 lean = new Vector3(0,18*s,23*s);
                helm.At(P(0.166f,0.022f,z),lean).Box(new Vector3(0.36f,0.14f,0.11f),black);
                helm.At(P(0.16f,0.024f,z+0.065f),lean).Box(new Vector3(0.295f,0.051f,0.035f),eye,0.82f);
                helm.At(P(0.19f,0.14f,z+0.02f),lean).Box(new Vector3(0.425f,0.095f,0.145f),stag ? edge : shell,0.77f);
                if (!hood)
                    helm.At(P(0.205f,0.193f,z+0.05f),lean).Box(new Vector3(0.435f,0.026f,0.12f),edge);
                helm.At(P(0.247f,-0.157f,z-0.074f),new Vector3(3,26*s,-s*19))
                    .Crystal(0.132f,0.18f,0.31f,5,stag ? edge : shell,black);
                if (hood || bell || giant)
                    for (int i=0;i<3;i++)
                        helm.At(P(0.04f+0.065f*i,-0.195f,z+0.019f-0.024f*i),new Vector3(-5,0,-6*s))
                            .Crystal(0.033f,0.1f,0.235f-0.037f*i,4,edge,shell);
                if (stag)
                {
                    Horn(helm, edge, shell, 0.132f, P(0.24f,0.23f,0), P(0.58f,0.49f,-0.12f), P(1.01f,0.6f,-0.16f),
                        P(1.29f,0.93f,-0.08f), P(1.34f,1.34f,0.1f));
                    Horn(helm, edge, shell, 0.084f, P(0.62f,0.5f,-0.12f),P(0.73f,0.87f,-0.06f),P(0.66f,1.23f,0.04f));
                    Horn(helm, edge, shell, 0.075f, P(1,0.6f,-0.16f),P(1.05f,0.95f,-0.21f),P(0.98f,1.12f,-0.16f));
                }
                else if (giant)
                {
                    Horn(helm,shell,edge,0.25f,P(0.25f,0.25f,0),P(0.58f,0.64f,-0.07f),P(0.91f,0.65f,-0.05f),
                        P(1.11f,0.33f,0.06f),P(1.05f,0,0.26f),P(0.82f,-0.14f,0.34f),P(0.66f,0.02f,0.43f),P(0.75f,0.22f,0.5f));
                    for(int i=0;i<6;i++)
                        helm.At(P(0.43f+i*0.038f,0.23f-0.137f*i,0.1f),new Vector3(0,0,15*s))
                            .Box(new Vector3(0.32f,0.147f,0.55f),i%2==0 ? edge : shell);
                }
                else if (kind == EnemyKind.Boss)
                {
                    Horn(helm,black,edge,0.195f,P(0.26f,0.18f,0),P(0.64f,0.32f,-0.13f),P(1.05f,0.63f,-0.19f),
                        P(1.22f,1,-0.04f),P(1.1f,1.41f,0.18f));
                    for(int i=0;i<4;i++)
                        coat.At(P(0.69f+i*0.17f,1.93f-i*0.2f,-0.46f),new Vector3(-54+i*7,128*s,0))
                            .Blade(0.42f,1.37f-0.14f*i,0.085f,black,Rgb("#9A2037"));
                }
                else if (frost || hood)
                {
                    for(int i=0;i<5;i++)
                        helm.At(P(0.36f,0.25f,-0.09f-i*0.073f),new Vector3(-32,0,s*(18+i*9)))
                            .Crystal(0.125f,0.19f,1.35f-i*0.12f,5,frost ? edge : shell,frost ? Rgb("#5982B8") : black);
                }

                for (int i=0; i<3; i++)
                {
                    float size = giant ? 1.16f : frost || hood ? 0.85f : 1;
                    Vector3 p = P((giant ? 1.04f : 0.78f)+i*0.071f,1.79f-0.15f*i,0.04f);
                    Vector3 tilt = new Vector3(9,0,-s*(14+i*7));
                    coat.At(p,tilt,Vector3.one*size).Lathe(new[] {new Vector2(0.54f,0),new Vector2(0.44f,0.155f),
                        new Vector2(0.18f,0.29f)},8,shell,0,Color.Lerp(shell,edge,0.24f));
                    coat.At(p,tilt,Vector3.one*size).Lathe(new[] {new Vector2(0.55f,-0.035f),new Vector2(0.54f,0.016f)},8,edge);
                    coat.At(P(0.305f,1.18f+i*0.152f,giant ? 0.755f : 0.46f),new Vector3(0,s*13,s*23))
                        .Box(new Vector3(0.61f,0.14f,0.145f),i==2 ? edge : shell,0.84f);
                }
                if(!giant && !hood)
                    coat.At(P(1.02f,1.86f,0),new Vector3(-14,0,-55*s)).Crystal(0.14f,0.74f,0.24f,5,shell,edge);
                var bracer = new MeshKit(922);
                bracer.At(Vector3.back*0.14f,new Vector3(90,0,0)).Lathe(new[] {new Vector2(0.29f,-0.15f),
                    new Vector2(0.25f,0.06f),new Vector2(0.17f,0.22f)},8,shell,0,edge);
                bracer.At(Vector3.back*0.3f,new Vector3(90,0,0)).Lathe(new[] {new Vector2(0.31f,0),new Vector2(0.29f,0.06f)},8,edge);
                bracer.Spawn("Vambrace",s<0 ? m.LeftArm : m.RightArm,m.Material);
            }
            helm.At(new Vector3(0,-0.026f,hood ? 0.59f : 0.51f),new Vector3(-6,0,0))
                .Crystal(stag ? 0.124f : 0.074f,0.29f,stag ? 0.63f : 0.4f,5,stag || giant ? edge : shell,black);
            helm.Spawn("Crowned mask",m.Head,m.Material);
            coat.At(new Vector3(0,1.34f,giant ? 0.89f : 0.61f)).Crystal(0.11f,0.18f,0.24f,5,eye);
            coat.Spawn("Mantle",m.Body,m.Material);
        }

        private static void Horn(MeshKit mesh, Color baseColor, Color band, float radius, params Vector3[] path)
        {
            for(int i=1;i<path.Length;i++)
            {
                Vector3 d = path[i]-path[i-1];
                float a = radius * (path.Length-i)/(path.Length-1);
                float b = radius * (path.Length-i-1)/(path.Length-1);
                Vector3 tilt = Quaternion.FromToRotation(Vector3.up,d).eulerAngles;
                mesh.At(path[i-1],tilt).Lathe(new[] {new Vector2(a,-a*0.32f),new Vector2(b,d.magnitude+b*0.32f)},8,baseColor);
                if(i==path.Length-1) continue;
                mesh.At(path[i],tilt).Lathe(new[] {new Vector2(b*1.23f,-b*0.3f),new Vector2(b*1.12f,b*0.16f)},8,band);
            }
        }
    }
}
