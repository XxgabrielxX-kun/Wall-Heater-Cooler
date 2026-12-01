using System;
using System.IO;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace ClimatizadoresDeParede
{
    public static class Diag
    {
        public static string Arquivo;
        public static void Escrever(string linha, bool limpar = false)
        {
            try
            {
                if (Arquivo == null) return;
                string t = DateTime.Now.ToString("HH:mm:ss") + " " + linha + Environment.NewLine;
                if (limpar) File.WriteAllText(Arquivo, t); else File.AppendAllText(Arquivo, t);
            }
            catch { }
        }
    }

    [StaticConstructorOnStartup]
    public static class TexturasAquecedor
    {
        public static readonly Graphic Apagado;

        static TexturasAquecedor()
        {
            Apagado = GraphicDatabase.Get<Graphic_Multi>("ClimaParede/Aquecedor_Off", ShaderDatabase.Cutout, Vector2.one, Color.white);
            Log.Message("[Climatizadores de Parede] v6 carregado.");
            try
            {
                ModContentPack meu = LoadedModManager.RunningModsListForReading
                    .FirstOrDefault(m => m.assemblies != null && m.assemblies.loadedAssemblies.Contains(typeof(Diag).Assembly));
                string raiz = meu?.RootDir ?? Path.GetDirectoryName(Path.GetDirectoryName(typeof(Diag).Assembly.Location));
                Diag.Arquivo = Path.Combine(raiz, "diagnostico.txt");
            }
            catch { }
            Diag.Escrever("v6 carregado. DLL em: " + typeof(Diag).Assembly.Location, true);

            // Diagnostico: de onde vem a definicao dos itens e quantas copias do mod estao ativas.
            foreach (string nome in new[] { "CdP_AquecedorDeParede", "CdP_ResfriadorDeParede" })
            {
                ThingDef d = DefDatabase<ThingDef>.GetNamedSilentFail(nome);
                string info = nome + ": classe=" + (d == null ? "NAO ENCONTRADO" : d.thingClass.FullName)
                    + ", pasta=" + (d?.modContentPack?.RootDir ?? "?") + ", mod=" + (d?.modContentPack?.Name ?? "?");
                Log.Message("[Climatizadores de Parede] " + info);
                Diag.Escrever(info);
            }
            var copias = LoadedModManager.RunningModsListForReading
                .Where(m => m.Name != null && m.Name.Contains("Climatizadores")).ToList();
            foreach (ModContentPack m in copias)
            {
                Log.Message("[Climatizadores de Parede] mod ativo: '" + m.Name + "' em " + m.RootDir);
                Diag.Escrever("mod ativo: '" + m.Name + "' packageId=" + m.PackageId + " em " + m.RootDir);
            }
            if (copias.Count > 1)
                Log.Warning("[Climatizadores de Parede] ATENCAO: " + copias.Count + " copias do mod ativas. Apague as antigas da pasta Mods.");
        }
    }

    // Aquecedor do jogo; com a serpentina apagada quando desligado, sem energia ou quebrado.
    public class Building_AquecedorParede : Building_Heater
    {
        private Graphic apagado;
        private bool? ultimoEstado;

        private bool Desligado
        {
            get
            {
                CompFlickable flick = GetComp<CompFlickable>();
                if (flick != null && !flick.SwitchIsOn) return true;
                return compPowerTrader != null && !compPowerTrader.PowerOn;
            }
        }

        private bool inspecionado;
        public override string GetInspectString()
        {
            if (!inspecionado) { inspecionado = true; Diag.Escrever("inspetor chamou a classe nova em " + Position); }
            string baseTexto = base.GetInspectString();
            string estado = "[Climatizadores v6] serpentina " + (Desligado ? "apagada" : "acesa");
            return string.IsNullOrEmpty(baseTexto) ? estado : baseTexto + "\n" + estado;
        }

        public override Graphic Graphic
        {
            get
            {
                bool desligado = Desligado;
                if (ultimoEstado != desligado)
                {
                    ultimoEstado = desligado;
                    Log.Message("[Climatizadores de Parede] aquecedor em " + Position + ": " + (desligado ? "APAGADO" : "ACESO"));
                    CompFlickable f = GetComp<CompFlickable>();
                    Diag.Escrever("aquecedor " + Position + ": " + (desligado ? "APAGADO" : "ACESO") + " (classe " + GetType().FullName
                        + ", flick=" + (f == null ? "sem" : f.SwitchIsOn.ToString()) + ", PowerOn=" + (compPowerTrader == null ? "sem" : compPowerTrader.PowerOn.ToString()) + ")");
                }
                if (!desligado) return base.Graphic;
                if (apagado == null)
                {
                    apagado = TexturasAquecedor.Apagado;
                    apagado.data = def.graphicData; // mesmos deslocamentos das quatro vistas
                }
                return apagado;
            }
        }
    }
}
