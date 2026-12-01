using RimWorld;
using UnityEngine;
using Verse;

namespace ClimatizadoresDeParede
{
    [StaticConstructorOnStartup]
    public static class TexturasVentoinha
    {
        public static readonly Material Fundo = MaterialPool.MatFrom("ClimaParede/Ventoinha_fundo", ShaderDatabase.Transparent);
        public static readonly Material Pas = MaterialPool.MatFrom("ClimaParede/Ventoinha_pas", ShaderDatabase.Transparent);
        public static readonly Material Grade = MaterialPool.MatFrom("ClimaParede/Ventoinha_grade", ShaderDatabase.Transparent);
    }

    // A refrigeração é a do aquecedor do jogo (energia negativa no XML); aqui só desenhamos a ventoinha.
    public class Building_ResfriadorParede : Building_Heater
    {
        private const float GrausPorTickForte = 9f;
        private const float GrausPorTickFraco = 3f;

        private float angulo;
        private int ultimoTick = -1;

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            base.DrawAt(drawLoc, flip);

            int agora = Find.TickManager.TicksGame;
            if (ultimoTick >= 0 && compPowerTrader != null && compPowerTrader.PowerOn)
            {
                int passou = Mathf.Clamp(agora - ultimoTick, 0, 15);
                bool forte = compTempControl != null && compTempControl.operatingAtHighPower;
                angulo = (angulo + passou * (forte ? GrausPorTickForte : GrausPorTickFraco)) % 360f;
            }
            ultimoTick = agora;

            // Posição (x, z) e tamanho (largura, altura) da ventoinha em cada vista, em células.
            // Leste/oeste usam a mesma arte da frente girada 90°, então só trocam de eixo.
            float x, z, largura, altura;
            int rot = Rotation.AsInt;
            if (rot == 0)      { x = -0.001f; z = 0.203f;  largura = 0.237f; altura = 0.205f; }  // parede ao norte
            else if (rot == 1) { x = 0.203f;  z = 0.001f;  largura = 0.205f; altura = 0.237f; }  // parede a leste
            else if (rot == 3) { x = -0.203f; z = -0.001f; largura = 0.205f; altura = 0.237f; }  // parede a oeste
            else return; // parede ao sul: só o topo do aparelho aparece

            Vector3 centro = drawLoc + Graphic.DrawOffset(Rotation) + new Vector3(x, 0f, z);

            Matrix4x4 cisalhamento = Matrix4x4.identity;
            Vector3 escala = new Vector3(largura, 1f, altura);

            Desenhar(TexturasVentoinha.Fundo, centro, 0.004f, cisalhamento, escala, 0f);
            Desenhar(TexturasVentoinha.Pas, centro, 0.006f, cisalhamento, escala, angulo);
            Desenhar(TexturasVentoinha.Grade, centro, 0.008f, cisalhamento, escala, 0f);
        }

        private static void Desenhar(Material material, Vector3 centro, float camada, Matrix4x4 cisalhamento, Vector3 escala, float giro)
        {
            centro.y += camada;
            Matrix4x4 matriz = Matrix4x4.TRS(centro, Quaternion.identity, Vector3.one)
                * cisalhamento
                * Matrix4x4.TRS(Vector3.zero, Quaternion.identity, escala)
                * Matrix4x4.TRS(Vector3.zero, Quaternion.AngleAxis(giro, Vector3.up), Vector3.one);
            Graphics.DrawMesh(MeshPool.plane10, matriz, material, 0);
        }
    }
}
