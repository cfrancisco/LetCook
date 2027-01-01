using System.Collections.Generic;
using System.Linq;
using Undercooked.Protocol;
using UnityEngine;

namespace Undercooked
{
    /// <summary>
    /// The helpers a researcher added in the configuration. They have no prefab and no asset: each one
    /// is a copy of a helper of the scene with its own model and colors.
    /// </summary>
    public static class AddedAssistants
    {
        // Breno: like the chef, his colored parts are one material in the hat and one in the body.
        private const int Template = 1;
        private const int ColoredSlotOfTheHat = 0;
        private const int ColoredSlotOfTheBody = 1;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        /// <summary>The helpers of the scene, in the order of AssistentIndex, and then the added ones.</summary>
        public static GameObject[] AddTo(GameObject[] characters)
        {
            return characters.Concat(Models().Select(model => Create(characters[Template], model))).ToArray();
        }

        /// <summary>Every helper of the session, with or without games left.</summary>
        public static IEnumerable<AssistentModel> AllModels()
        {
            return Resources.LoadAll<AssistentModel>("Assistant").OrderBy(m => m.AssistentIndex).Concat(Models());
        }

        private static IEnumerable<AssistentModel> Models()
        {
            var assistants = ProtocolSession.Config.Assistants;
            for (int i = ProtocolConfig.AssistantNames.Length; i < assistants.Count; i++)
            {
                yield return AssistentModel.Of(assistants[i], i);
            }
        }

        private static GameObject Create(GameObject template, AssistentModel model)
        {
            var character = Object.Instantiate(template, template.transform.parent);
            character.SetActive(false);
            character.name = "Assistent " + model.Nickname;
            character.GetComponent<AssistantController>().model = model;

            var outfit = ProtocolSession.Config.Assistants[model.AssistentIndex].Outfit;
            var renderers = character.GetComponentsInChildren<MeshRenderer>(true);
            Paint(renderers.Single(r => r.name == "Hat"), ColoredSlotOfTheHat, outfit.Hat);
            Paint(renderers.Single(r => r.name == "Body"), ColoredSlotOfTheBody, outfit.Clothes);
            return character;
        }

        private static void Paint(Renderer renderer, int slot, Color color)
        {
            // A copy, so that the helper who was the template keeps the color.
            var materials = renderer.sharedMaterials;
            materials[slot] = new Material(materials[slot]);
            materials[slot].SetColor(BaseColor, color);
            renderer.sharedMaterials = materials;
        }
    }
}
