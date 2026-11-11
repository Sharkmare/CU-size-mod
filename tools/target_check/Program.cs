using System;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace TargetCheck
{
    public static class Program
    {
        private static readonly string[] GameMethods =
        {
            "Body.Attack", "Body.Update", "Body.Stand", "Body.Ragdoll", "Body.HoldingItem", "Body.GetItem",
            "Limb.ImpactDamage", "ConsoleScript.RegisterAllCommands", "ConsoleScript.LogToConsole", "Command..ctor",
        };

        private static readonly string[] GameFields =
        {
            "Body.baseMass", "Body.origColSize", "Body.heightMultiplier", "Body.col", "Body.slots", "Body.limbs", "Body.rb",
            "Body.standing", "Body.maxEncumberance", "Body.totalEncumberance", "Body.overEncumberance", "Body.hunger",
            "Body.handSlot", "Body.isRight", "Limb.baseMass", "Limb.rb", "Limb.isVital", "Limb.skinHealth", "Limb.muscleHealth",
            "ConsoleScript.instance", "ConsoleScript.Commands", "AttackInfo.damage", "AttackInfo.structuralDamage",
            "AttackInfo.distance", "SteamManager.disableAchievements", "PlayerCamera.main", "PlayerCamera.body",
        };

        private static readonly string[] TogetherMethods =
        {
            "Together.Body_Attack_MultiplayerPatch.DoPVPMeleeDamage", "Together.NetBody.GetRealFullEncumberanceOfBody",
            "Together.MedicalSync.Server_QueueSendCharacterHealth", "Together.Con.RegisterCommand_LocalOnly",
            "Together.Con.UpdatePlayerListAutocomplete", "Together.Con.GetPlayersForCommand",
            "Together.Multiplayer.RegisterCustomServerReceiver", "Together.Multiplayer.RegisterCustomClientReceiver",
            "Together.Multiplayer.CreateNamedWriter", "Together.Net.Client_Send", "Together.Net.Server_SendTo",
        };

        public static int Main(string[] arguments)
        {
            int missing = 0;
            missing += Check(arguments[0], GameMethods, GameFields);
            missing += Check(arguments[1], TogetherMethods, new string[0]);
            Console.WriteLine(missing == 0 ? "all targets resolve" : missing + " missing");
            return missing == 0 ? 0 : 1;
        }

        private static int Check(string dllPath, string[] methods, string[] fields)
        {
            int missing = 0;
            using (FileStream stream = File.OpenRead(dllPath))
            using (PEReader pe = new PEReader(stream))
            {
                MetadataReader reader = pe.GetMetadataReader();
                foreach (string wanted in methods)
                {
                    bool found = reader.TypeDefinitions.Select(reader.GetTypeDefinition).Any(type =>
                        FullName(reader, type) == TypePart(wanted) &&
                        type.GetMethods().Select(reader.GetMethodDefinition).Any(method => reader.GetString(method.Name) == MemberPart(wanted)));
                    Console.WriteLine((found ? "ok      " : "MISSING ") + "method " + wanted);
                    if (!found) missing++;
                }
                foreach (string wanted in fields)
                {
                    bool found = reader.TypeDefinitions.Select(reader.GetTypeDefinition).Any(type =>
                        FullName(reader, type) == TypePart(wanted) &&
                        (type.GetFields().Select(reader.GetFieldDefinition).Any(field => reader.GetString(field.Name) == MemberPart(wanted)) ||
                         type.GetProperties().Select(reader.GetPropertyDefinition).Any(property => reader.GetString(property.Name) == MemberPart(wanted))));
                    Console.WriteLine((found ? "ok      " : "MISSING ") + "member " + wanted);
                    if (!found) missing++;
                }
            }
            return missing;
        }

        private static string FullName(MetadataReader reader, TypeDefinition type)
        {
            string name = reader.GetString(type.Name);
            string space = reader.GetString(type.Namespace);
            return space.Length == 0 ? name : space + "." + name;
        }

        private static string TypePart(string wanted)
        {
            return wanted.Substring(0, wanted.LastIndexOf('.') == wanted.Length - 5 && wanted.EndsWith("..ctor") ? wanted.IndexOf("..ctor", StringComparison.Ordinal) : wanted.LastIndexOf('.'));
        }

        private static string MemberPart(string wanted)
        {
            return wanted.EndsWith("..ctor") ? ".ctor" : wanted.Substring(wanted.LastIndexOf('.') + 1);
        }
    }
}
