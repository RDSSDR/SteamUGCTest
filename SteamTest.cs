using Landfall.Haste;
using Landfall.Modding;
using Steamworks;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Localization;
using Zorro.Core.CLI;
using Zorro.Settings;
using Zorro.UI.Modal;

namespace SteamTest
{
    [LandfallPlugin]
    public class SteamTest
    {
        static SteamTest()
        {
            Debug.Log("Hello from SteamTest!");

            if (ConsoleHandler.TypeParsers != null)
            {
                ConsoleHandler.TypeParsers[typeof(ulong)] = (CLITypeParser)Activator.CreateInstance(typeof(ULongCLIParser));
            }
            else
            {
                On.Zorro.Core.CLI.ConsoleHandler.Initialize += ConsoleHandler_Initialize;
            }
        }

        private static void ConsoleHandler_Initialize(On.Zorro.Core.CLI.ConsoleHandler.orig_Initialize orig, List<ConsoleCommand> consoleCommands, Dictionary<Type, CLITypeParser> typeParsers)
        {
            typeParsers[typeof(ulong)] = (CLITypeParser)Activator.CreateInstance(typeof(ULongCLIParser));

            orig(consoleCommands, typeParsers);
        }

        [ConsoleCommand]
        public async static void TestGet(ulong id)
        {
            PublishedFileId_t fileId = new PublishedFileId_t(id);

            List<UgcItem> items = await ModManager.FetchUgcItems(new PublishedFileId_t[] { fileId }, false);
            if (items.Count == 0)
            {
                Debug.Log($"No item found with ID {id}");
                return;
            }
            UgcItem item = items[0];

            ModalButtonsOption bodyContentOption = new ModalButtonsOption(new ModalButtonsOption.Option[2]
            {
                new ModalButtonsOption.Option("Open Mod Page", delegate
                {
                    PublishedFileId_t publishedFileId_t = items[0].Details.m_nPublishedFileId;
                    SteamFriends.ActivateGameOverlayToWebPage("https://steamcommunity.com/sharedfiles/filedetails/?id=" + publishedFileId_t.ToString());
                }),
                new ModalButtonsOption.Option("Install", async delegate
                {
                    try
                    {
                        await InstallRecursively(item.Details.m_nPublishedFileId);
                    }
                    catch (Exception exception)
                    {
                        Debug.LogException(exception);
                    }
                })
            });

            Modal.OpenModal(new DefaultHeaderModalOption("", $"Subscribe to {item.Details.m_rgchTitle} and dependencies"), bodyContentOption);
        }

        public async static Awaitable InstallRecursively(PublishedFileId_t item)
        {
            List<PublishedFileId_t> toInstall = new List<PublishedFileId_t>();

            toInstall.Add(item);

            while (toInstall.Count > 0)
            {
                PublishedFileId_t nextId = toInstall[0];
                toInstall.RemoveAt(0);

                RemoteStorageSubscribePublishedFileResult_t remoteStorageSubscribePublishedFileResult_t = await SteamUGC.SubscribeItem(nextId).ToAsync<RemoteStorageSubscribePublishedFileResult_t>();

                if (remoteStorageSubscribePublishedFileResult_t.m_eResult != EResult.k_EResultOK)
                {
                    Debug.LogError($"Failed to subscribe to item {nextId}: {remoteStorageSubscribePublishedFileResult_t.m_eResult}");
                    continue;
                }
                else
                {
                    Debug.Log($"Subscribed to item {nextId}: {remoteStorageSubscribePublishedFileResult_t.m_eResult}");
                }

                List<UgcItem> items = await ModManager.FetchUgcItems(new PublishedFileId_t[] { nextId }, true);
                if (items.Count == 0)
                {
                    Debug.LogWarning($"Could not find item {nextId} while installing dependencies.");
                    continue;
                }
                PublishedFileId_t[] unsubscribed = GetUnsubscribedItems(items[0].Children);
                toInstall.AddRange(unsubscribed);
            }
        }

        public static PublishedFileId_t[] GetUnsubscribedItems(PublishedFileId_t[] itemIds)
        {
            List<PublishedFileId_t> unsubscribedItems = new List<PublishedFileId_t>();
            foreach (PublishedFileId_t itemId in itemIds)
            {
                uint state = SteamUGC.GetItemState(itemId);
                if ((state & (uint)EItemState.k_EItemStateSubscribed) == 0)
                {
                    unsubscribedItems.Add(itemId);
                }
            }
            return unsubscribedItems.ToArray();
        }
    }
}
