using SpacerUnion.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace SpacerUnion
{
    // The tree itself: what the editor tells about its vobs
    public partial class ObjTree
    {
        static bool IsWaypointReload = false;

        

  
        public static int CreateAndGetFolder(string className)
        {

            //ConsoleEx.WriteLineYellow("CreateAndGetFolder: " + className);

            if (_folderCache.TryGetValue(className, out TreeNode existingNode))
            {
                //ConsoleEx.WriteLineYellow("\tCache: " + className);
                
                // Checking if this node really exists!
                if (existingNode.TreeView != null)
                    return existingNode.Index;
                else
                    _folderCache.Remove(className); 

            }
                

            // Not in cache? Look for in (a new entry)
            TreeNodeCollection nodes = OrbisNeu.objTreeWin.globalTree.Nodes;

            for (int i = 0; i < nodes.Count; i++)
            {
                if (nodes[i].Text == className && nodes[i].Tag is Constants.TAG_FOLDER)
                {
                    //ConsoleEx.WriteLineYellow("\tList: " + className);
                    _folderCache[className] = nodes[i];
                    return nodes[i].Index;
                }
            }


            TreeNode newNode = nodes.Add(className);
            newNode.Tag = Constants.TAG_FOLDER;
            newNode.ImageIndex = 0;
            newNode.SelectedImageIndex = 0;

            _folderCache[className] = newNode;

            //ConsoleEx.WriteLineYellow("\tNew: " + className);

            return newNode.Index;

        }

        public static void ApplyNodeImage(string className, TreeNode node, bool isNew=false)
        {
            if (isNew)
            {
                node.ImageIndex = 3;
                node.SelectedImageIndex = 3;
                return;
            }
            /*
            if (className == "zCVobWaypoint" || className == "zCVobSpot")
            {
                node.ImageIndex = 1;
                node.SelectedImageIndex = 1;
            }
            else
            */
           // {
                node.ImageIndex = 1;
                node.SelectedImageIndex = 1;
           // }

            if (node.Tag.ToString() == Constants.TAG_FOLDER)
            {
                node.ImageIndex = 0;
                node.SelectedImageIndex = 0;
            }

        }

        [DllExport]
        public static void CreateTree()
        {

            // Temporary list for our data
            var nodesTreeData = new Dictionary<string, TreeNode>();

            //  Folders nodes
            foreach (var className in globalEntries.Values.Select(e => e.className).Distinct())
            {
                //new node for FOLDER
                var newNode = new TreeNode(className)
                {
                    ImageIndex = 0,
                    SelectedImageIndex = 0,
                    Tag = Constants.TAG_FOLDER
                };

                nodesTreeData[className] = newNode;
            }

            // Creating main tree of nodes
            foreach (var entry in globalEntries.Values)
            {
                var newNode = new TreeNode(entry.name)
                {
                    Tag = entry.zCVob,
                    ImageIndex = 1,
                    SelectedImageIndex = 1
                };

                //Parent node
                TreeNode parentNode = null;

                // if it is levelCompo, OR vob has no parent (WP), OR parent is LevelCompo => just add it in FOLDER
                if (entry.isLevel || entry.parent == 0 || (entry.parentEntry != null && entry.parentEntry.isLevel))
                {
                    parentNode = nodesTreeData[entry.className];
                }
                else if (entry.parentEntry != null)
                {
                    // if it is a vob inside another vob
                    if (!entry.parentEntry.isLevel)
                    {
                        if (entry.parentEntry.node == null)
                        {
                            noParentCount++;
                            ConsoleEx.WriteLineRed(noParentCount + " ParentNode " + Utils.ToHex(entry.parent) + " is null: " + entry.name);
                            continue;
                        }

                        parentNode = entry.parentEntry.node;
                    }
                }
                else
                {
                    noParentCount++;
                    ConsoleEx.WriteLineRed(noParentCount + " ParentEntry " + Utils.ToHex(entry.parent) + " is null: " + entry.name);
                    continue;
                }

                parentNode.Nodes.Add(newNode);
                newNode.Tag = entry.zCVob;
                entry.node = newNode;
            }

            var globalTree = OrbisNeu.objTreeWin.globalTree;
            Helper.BeginUpdateFast(globalTree);
            try
            {
                foreach (var entry in nodesTreeData.Values)
                {
                    if (entry.Nodes.Count > 0)
                    {
                        globalTree.Nodes.Add(entry);
                    }
                }
            }
            finally
            {
                Helper.EndUpdateFast(globalTree);
            }

            Console.WriteLine($"Total entries: {globalEntries.Count}, No parent cases: {noParentCount}");


            /*
            noParentCount = 0;

            foreach (var entry in globalEntries)
            {
                AddVobToNodes(entry.Value);
            }

            ConsoleEx.WriteLineGreen("Tree is ready. GlobalEntries count: " + globalEntries.Count);
            */

        }

        public static void AddVobToNodes(TreeEntry entry)
        {
            TreeNodeCollection nodes = OrbisNeu.objTreeWin.globalTree.Nodes;

            string className = entry.className;

            int classNameFoundPos = -1;

            classNameFoundPos = CreateAndGetFolder(className);

            // levelCompo or a vob without a parent
            if (entry.isLevel || entry.parent == 0)
            {
                TreeNode node = nodes[classNameFoundPos].Nodes.Add(entry.name);
                node.Tag = entry.zCVob;
                
                entry.node = node;

                ApplyNodeImage(className, node);

            }
            else if (entry.parentEntry != null)
            {
                if (!entry.parentEntry.isLevel)
                {
                    TreeNode parentNode = entry.parentEntry.node;

                    if (parentNode == null)
                    {
                        noParentCount++;


                        ConsoleEx.WriteLineRed(noParentCount + " ParentNode " + Utils.ToHex(entry.parent) + " is null: " + entry.name);
                        return;
                    }


                    string name = entry.name; //entry.zCVob + " " + entry.name + "[" + entry.parent + "]"
                                              //Console.WriteLine("Parent ok");

                    TreeNode node = parentNode.Nodes.Add(name);
                    node.Tag = entry.zCVob;
                    node.ImageIndex = 1;
                    node.SelectedImageIndex = 1;
                    entry.node = node;
                    ApplyNodeImage(className, node);


                }
                else
                {
                    string name = entry.name; //"!!! : " + entry.zCVob + " " + entry.name + "[" + entry.parent + "]"


                    TreeNode node = nodes[classNameFoundPos].Nodes.Add(name);
                    node.Tag = entry.zCVob;
                    node.ImageIndex = 1;
                    node.SelectedImageIndex = 1;
                    entry.node = node;
                    ApplyNodeImage(className, node);
                }

            }
            else
            {
                noParentCount++;


                ConsoleEx.WriteLineRed(noParentCount + " ParentEntry " + Utils.ToHex(entry.parent) + " is null: " + entry.name);


                Utils.WriteToFile(String.Format("AddVobToNodes: Parent entry is null, parent {0}, name {1}", entry.parent, entry.name));
            }

        }




        [DllExport]

        public static void ClearSelectedObjectInObjTree()
        {
            OrbisNeu.objTreeWin.globalTree.SelectedNode = null;
        }


        [DllExport]
        public static void ClearAllEntries()
        {
            var globalTree = OrbisNeu.objTreeWin.globalTree;
            var quickTree = OrbisNeu.objTreeWin.quickTree;
            bool globalUpdateStarted = false;
            bool quickUpdateStarted = false;
            try
            {
                Helper.BeginUpdateFast(globalTree);
                globalUpdateStarted = true;
                Helper.BeginUpdateFast(quickTree);
                quickUpdateStarted = true;

                globalTree.Nodes.Clear();
                quickTree.Nodes.Clear();
               // OrbisNeu.objTreeWin.matTree.Nodes.Clear();

                globalEntries.Clear();
                matEntries.Clear();
                quickVobMan.Clear();
                _folderCache.Clear();
                tempEntries.Clear();

                //OrbisNeu.objTreeWin.tabControlObjectList.SelectedIndex = 0;

                CreateAndGetFolderQuickTree(Localizator.Get("QUICKVOBS_PARENT"));
                CreateAndGetFolderQuickTree(Localizator.Get("QUICKVOBS_ACCESS"));
            }
            finally
            {
                if (quickUpdateStarted)
                    Helper.EndUpdateFast(quickTree);
                if (globalUpdateStarted)
                    Helper.EndUpdateFast(globalTree);
            }
        }




        // updating the parent of an existing vob
        [DllExport]
        public static void updateParentAddNode(uint ptr, uint ptrParent)
        {
            if (ptr == 0)
            {
                return;
            }

            TreeEntry entryParent = null;
            TreeEntry entry = null;

            bool debug = false; // debug output to console
            bool timing = false; // timing output to console (diagnosing slow conversion)
            var sw = System.Diagnostics.Stopwatch.StartNew();

            try
            {
                entryParent = globalEntries
                    .Where(x => x.Value.zCVob == ptrParent)
                    .Select(pair => pair.Value)
                    .FirstOrDefault();

                entry = globalEntries
                    .Where(x => x.Value.zCVob == ptr)
                    .Select(pair => pair.Value)
                    .FirstOrDefault();
            }
            catch
            {
                Utils.Error("updateParentAddNode fail. No parent found. Addr vob: " + Utils.ToHex(ptr));
            }

            long tScan = sw.ElapsedMilliseconds;

            if (debug && (entry == null || entryParent == null))
            {
                ConsoleEx.WriteLineGreen("[XFER] addNode: vob=" + Utils.ToHex(ptr)
                    + " parent=" + Utils.ToHex(ptrParent)
                    + " entry=" + (entry != null ? "ok" : "NULL")
                    + " entryParent=" + (entryParent != null ? "ok(" + entryParent.name + ")" : "NULL"));
            }

            if (entryParent != null && entry != null)
            {
                ConsoleEx.WriteLineGreen("Updating the parent of the vob: " + entry.name);

                // detach from the old parent first: a stale childs reference makes
                // RemoveChildNodesRecursive(old parent) delete the already moved node
                // (convert of nested vobs: children move to the new vob before the
                // old one is removed). Always remove before re-add, including the
                // same-parent case: recursive parent updates would otherwise append
                // duplicates of children already listed in the parent
                if (entry.parentEntry != null)
                {
                    bool wasListed = entry.parentEntry.childs.Remove(entry);

                    if (debug)
                    {
                        ConsoleEx.WriteLineGreen("[XFER] addNode: vob=" + Utils.ToHex(ptr)
                            + " detach from old parent " + Utils.ToHex(entry.parent)
                            + " (" + (wasListed ? "was listed" : "NOT listed") + ")");
                    }
                }

                entry.parent = ptrParent;
                entry.parentEntry = entryParent;
                entryParent.childs.Add(entry);

                TreeNodeCollection nodes = OrbisNeu.objTreeWin.globalTree.Nodes;

                AddVobToNodes(entry);


                Utils.AddInfoUserAction("[~]: " + Localizator.Get("PARENT_CHANGE_OK")
                    + " " + entry.ToString(), Theme.IsDark ? Color.FromArgb(255, 255, 255, 0) : Color.DarkViolet);
            }

            
            //ConsoleEx.WriteLineGreen("Всего вобов в списке: " + globalEntries.Count);
            countNodeView = 0;
            //CalcNodesCount(OrbisNeu.objTreeWin.globalTree.Nodes);
           // ConsoleEx.WriteLineGreen("C#: Всего узлов TreeView: " + countNodeView);

            if (timing)
                ConsoleEx.WriteLineGreen("[XFER] addNode: vob=" + Utils.ToHex(ptr)
                    + " scanMs=" + tScan
                    + " nodeMs=" + (sw.ElapsedMilliseconds - tScan)
                    + " totalMs=" + sw.ElapsedMilliseconds);

        }
        [DllExport]
        public static void UpdateParentRemoveNode(uint ptr)
        {
            if (ptr == 0)
            {
                return;
            }

            TreeEntry entry = null;


            //ConsoleEx.WriteLineGreen("UpdateParentRemoveNode");

            try
            {
                entry = globalEntries
                    .Where(x => x.Value.zCVob == ptr)
                    .Select(pair => pair.Value)
                    .FirstOrDefault();
        
            }
            catch
            {
                Utils.Error("C#: UpdateParentRemoveNode fail. No vob found in globalList. Addr: " + Utils.ToHex(ptr));
            }

            if (entry != null)
            {
                if (entry.node != null)
                {
                    entry.node.Remove();

                    if (entry.parentEntry != null)
                    {
                        entry.parentEntry.childs.Remove(entry);
                    }
                }
                else
                {
                    ConsoleEx.WriteLineGreen("UpdateParentRemoveNode: entry.node is null (already detached): " + Utils.ToHex(ptr));
                }
            }
            else
            {
                ConsoleEx.WriteLineGreen("UpdateParentRemoveNode: no entry found for vob: " + Utils.ToHex(ptr));
            }
        }



        [DllExport]
        public static void UpdateVobName(uint ptr)
        {
            if (ptr == 0)
            {
                return;
            }

            Stopwatch s = new Stopwatch();
            s.Start();

            string name = Imports.Stack_PeekString();

            TreeEntry entry = null;

            try
            {
                entry = globalEntries
                    .Where(x => x.Value.zCVob == ptr)
                    .Select(pair => pair.Value)
                    .FirstOrDefault();
            }
            catch
            {
                ConsoleEx.WriteLineRed("UpdateName fail. No vob found in globalList. Addr: " + Utils.ToHex(ptr));

                Utils.WriteToFile(String.Format("UpdateName: No vob found in globalList addr: {0}, name {1}", Utils.ToHex(ptr), name));
            }


            if (entry != null)
            {
                if (entry.node != null)
                {
                    entry.name = name;
                    entry.node.Text = name;
                    OrbisNeu.objTreeWin.globalTree.SelectedNode = entry.node;
                }
            }


            ConsoleEx.WriteLineGreen("UpdateName for vob: " + Utils.ToHex(ptr));


        }


        [DllExport]
        public static void SelectNode(uint ptr)
        {
            TreeEntry entry = null;


            entry = globalEntries
                    .Where(x => x.Value.zCVob == ptr)
                    .Select(pair => pair.Value)
                    .FirstOrDefault();

            if (entry != null)
            {
                if (entry.node != null)
                {
                    OrbisNeu.objTreeWin.globalTree.SelectedNode = entry.node;
                    OrbisNeu.objTreeWin.globalTree.SelectedNode.Expand();
                }
            }
        }

        [DllExport]
        public static void OnSelectVob(uint ptr)
        {

            if (ptr == 0)
            {
                return;
            }

            TreeEntry entry = null;


            entry = globalEntries
                    .Where(x => x.Value.zCVob == ptr)
                    .Select(pair => pair.Value)
                    .FirstOrDefault();


           // ConsoleEx.WriteLineGreen("OnSelectVob: " + Utils.ToHex(ptr));


            if (entry != null)
            {
                if (entry.node != null)
                {
                    OrbisNeu.objTreeWin.globalTree.SelectedNode = entry.node;

                    if (OrbisNeu.objTreeWin.globalTree.Visible)
                    {
                        OrbisNeu.objTreeWin.globalTree.SelectedNode.EnsureVisible();
                    }
                    
                }
                else
                {
                    Utils.Error("OnSelectVob: entry.node is null, key/addr/vob is " + Utils.ToHex(ptr));
                }
               
            }
            else
            {
                Utils.Error("OnSelectVob: No key/addr/vob found in globalList. Key: " + Utils.ToHex(ptr));
            }
        }


        // total nested entries that go with the subtree (for the batch removal log)
        static int CountEmbeddedChilds(TreeEntry entry)
        {
            int count = 0;

            for (int i = 0; i < entry.childs.Count; i++)
            {
                count += 1 + CountEmbeddedChilds(entry.childs[i]);
            }

            return count;
        }

        public static void RemoveChildNodesRecursive(TreeEntry entry)
        {
            bool debug = false; // debug output to console

            // iterate over a copy: the recursive call detaches itself from
            // entry.childs (see below), which would shift the loop otherwise
            var childsCopy = new List<TreeEntry>(entry.childs);

            for (int i = 0; i < childsCopy.Count; i++)
            {
                if (debug)
                {
                    ConsoleEx.WriteLineGreen("[RMR] cascade child: " + Utils.ToHex(childsCopy[i].zCVob)
                        + " \"" + childsCopy[i].name + "\" from parent " + Utils.ToHex(entry.zCVob)
                        + " node=" + (childsCopy[i].node != null ? "yes" : "NULL"));
                }

                RemoveChildNodesRecursive(childsCopy[i]);
            }

            if (entry.node != null)
            {
                //ConsoleEx.WriteLineGreen("Remove node: " + entry.node.Text + " Parent: " + Utils.ToHex(entry.parent));
                var entryQuick = quickVobMan.GetEntryByRealNode(entry.node);

                if (entryQuick != null)
                {
                    OrbisNeu.objTreeWin.quickTree.Nodes.Remove(entryQuick.quickNode);
                    quickVobMan.Remove(entryQuick);
                    
                }
                entry.node.Remove();
            }
            else
            {
                //ConsoleEx.WriteLineGreen("Remove node failure. Node is null");
            }

            // detach from the parent's childs list: a dead entry left there produces
            // stale cascades on later removals (convert of nested vobs)
            if (entry.parentEntry != null)
            {
                entry.parentEntry.childs.Remove(entry);
            }

            entry.childs.Clear();
            entry.toDelete = true;
            entry.node = null;
        }

        public static void CalcNodesCount(TreeNodeCollection nodes)
        {
            for (int i = 0; i < nodes.Count; i++)
            {
                CalcNodesCount(nodes[i].Nodes);

                if (nodes[i].Tag != null && nodes[i].Tag.ToString() != Constants.TAG_FOLDER)
                {
                    countNodeView++;
                }

            }


        }

        [DllExport]
        public static void ReloadWaypoint()
        {
            //ConsoleEx.WriteLineGreen("C#: Перестраиваю список вейпоинтов в интерфейсе: Кол-во вобов в списке " + globalEntries.Count);

            var globalTree = OrbisNeu.objTreeWin.globalTree;
            Helper.BeginUpdateFast(globalTree);
            try
            {
                foreach (var entry in tempEntries)
                {
                    AddVobToNodes(entry.Value);
                }

                IsWaypointReload = false;
                tempEntries.Clear();
            }
            finally
            {
                Helper.EndUpdateFast(globalTree);
            }

            //ConsoleEx.WriteLineGreen("C#: Дерево вейпоинтов обновлено заполнено. Всего записей: " + globalEntries.Count);
        }
        
        [DllExport]
        public static void ClearWaypoints()
        {

            //ConsoleEx.WriteLineGreen("C#: Начало очистки вейпоинтов: Кол-во вобов в списке " + globalEntries.Count);


            TreeNode node = OrbisNeu.objTreeWin.globalTree.SelectedNode;

            // if a waypoint is selected, drop the selection: the node is going to be removed, and a node
            // that is still selected makes the tree throw
            if (node != null)
            {
                string tag = node.Tag.ToString();

                if (tag != Constants.TAG_FOLDER && tag.Length > 0)
                {
                    uint addr = Convert.ToUInt32(node.Tag);

                    if (globalEntries[addr].className == "zCVobWaypoint")
                    {
                        OrbisNeu.objTreeWin.globalTree.SelectedNode = null;
                    }
                }
            }

         
            var waypointsNodesList = globalEntries
                        .Where(pair => pair.Value.className == "zCVobWaypoint")
                        .ToDictionary(pair => pair.Key, pair => pair.Value);



            var globalTree = OrbisNeu.objTreeWin.globalTree;
            Helper.BeginUpdateFast(globalTree);
            try
            {
                foreach (var entry in waypointsNodesList)
                {
                    if (entry.Value.node != null)
                    {
                        entry.Value.node.Remove();
                    }
                }

                globalEntries = globalEntries
                            .Where(pair => pair.Value.className != "zCVobWaypoint")
                            .ToDictionary(pair => pair.Key, pair => pair.Value);


                IsWaypointReload = true;
                tempEntries.Clear();
            }
            finally
            {
                Helper.EndUpdateFast(globalTree);
            }
           // ConsoleEx.WriteLineGreen("Clean waypoints. All vobs count: " + globalEntries.Count);

        }
        static readonly HashSet<uint> pendingVobRemoves = new HashSet<uint>();

        public static void BeginVobRemovalBatch()
        {
            vobRemovalBatchDepth++;
        }

        public static void EndVobRemovalBatch()
        {
            bool debug = false; // debug output to console

            if (vobRemovalBatchDepth > 0)
            {
                vobRemovalBatchDepth--;
            }

            if (vobRemovalBatchDepth > 0 || pendingVobRemoves.Count == 0)
            {
                if (debug) ConsoleEx.WriteLineGreen("[REMOVE] EndBatch: early return");
                return;
            }

            if (debug) ConsoleEx.WriteLineGreen("[REMOVE] EndBatch: start pending=" + pendingVobRemoves.Count);

            var globalTree = OrbisNeu.objTreeWin.globalTree;
            var removedCount = 0;
            var embeddedCount = 0;

            Helper.BeginUpdateFast(globalTree);
            Helper.BeginUpdateFast(OrbisNeu.objTreeWin.quickTree);
            try
            {
                // One scan for the whole batch, matching the per-vob search by entry address
                // (the dictionary key may differ from the entry's live vob address).
                var doomed = globalEntries
                        .Where(pair => pendingVobRemoves.Contains(pair.Value.zCVob) && !pair.Value.toDelete)
                        .Select(pair => pair.Value)
                        .ToList();

                if (debug) ConsoleEx.WriteLineGreen("[REMOVE] EndBatch: doomed=" + doomed.Count);

                foreach (var entry in doomed)
                {
                    if (!entry.toDelete)
                    {
                        // count nested children before removal (they go with the subtree);
                        // nested doomed entries are already toDelete by then - no double count
                        embeddedCount += CountEmbeddedChilds(entry);

                        RemoveChildNodesRecursive(entry);
                        removedCount++;
                    }
                }

                if (debug) ConsoleEx.WriteLineGreen("[REMOVE] EndBatch: tree nodes removed=" + removedCount);

                // One dictionary pass for the whole batch (was one per removed vob).
                globalEntries = globalEntries
                        .Where(pair => !pair.Value.toDelete)
                        .ToDictionary(pair => pair.Key, pair => pair.Value);
            }
            finally
            {
                Helper.EndUpdateFast(OrbisNeu.objTreeWin.quickTree);
                Helper.EndUpdateFast(globalTree);
            }

            // Search results: one reverse pass instead of Contains+RemoveAt per vob.
            var searchList = OrbisNeu.objectsWin.listBoxSearchResult;
            searchList.BeginUpdate();
            try
            {
                for (int i = ObjectsWin.searchResultVobsAddr.Count - 1; i >= 0; i--)
                {
                    if (pendingVobRemoves.Contains(ObjectsWin.searchResultVobsAddr[i]))
                    {
                        ObjectsWin.searchResultVobsAddr.RemoveAt(i);
                        searchList.Items.RemoveAt(i);
                    }
                }
            }
            finally
            {
                searchList.EndUpdate();
            }

            if (debug) ConsoleEx.WriteLineGreen("[REMOVE] EndBatch: pre vobList/errorForm");

            OrbisNeu.vobList.OnVobDeleteBatch(pendingVobRemoves);
            OrbisNeu.errorForm.OnRemoveVobBatch(pendingVobRemoves);

            // If the tree selection still points at a removed vob, deselect it: the final
            // AfterSelect below must not call Extern_SelectVobSync on a freed address.
            var selNode = globalTree.SelectedNode;
            // The tree may have moved the selection to a class folder: its tag is text, not an address.
            if (selNode != null && selNode.Tag is uint selVob && pendingVobRemoves.Contains(selVob))
            {
                if (debug) ConsoleEx.WriteLineGreen("[REMOVE] EndBatch: selected node is a removed vob, deselecting");
                globalTree.SelectedNode = null;
            }

            pendingVobRemoves.Clear();

            if (debug) ConsoleEx.WriteLineGreen("[REMOVE] EndBatch: pre CleanProps");

            ObjectsWindow.CleanProps();

            if (debug) ConsoleEx.WriteLineGreen("[REMOVE] EndBatch: post CleanProps sel=" + (globalTree.SelectedNode != null));

            Utils.AddInfoUserAction("[-]: " + Localizator.Get("WIN_INFO_SHOW_ACTION_VOB_REMOVED")
                + " x" + removedCount, Theme.IsDark ? Color.FromArgb(255, 255, 255, 0) : Color.DarkRed);
            ConsoleEx.WriteLineGreen("OnVobRemove batch: removed " + removedCount
                + " (embedded " + embeddedCount + "), all vobs count: " + globalEntries.Count);

            if (globalTree.SelectedNode != null)
            {
                OrbisNeu.objTreeWin.globalTree_AfterSelect(null, null);
            }
        }

        [DllExport]
        public static void OnVobRemove(uint vob)
        {
            if (vob == 0)
            {
                return;
            }

            if (vobRemovalBatchDepth > 0)
            {
                pendingVobRemoves.Add(vob);
                return;
            }

            bool timing = false; // timing output to console (diagnosing slow conversion)
            var sw = System.Diagnostics.Stopwatch.StartNew();

            TreeNodeCollection nodes = OrbisNeu.objTreeWin.globalTree.Nodes;

           // ConsoleEx.WriteLineGreen("OnVobRemove: " + Utils.ToHex(vob));
            //ConsoleEx.WriteLineGreen("All vobs count: " + globalEntries.Count);

            List<TreeEntry> entries = globalEntries
                    .Where(pair => pair.Value.zCVob == vob)
                    .Select(pair => pair.Value)
                    .ToList();

            long tScan = sw.ElapsedMilliseconds;


            //Console.WriteLine("Found entries with Vob value: " + entries.Count);

            if (entries.Count > 0)
            {
                TreeEntry entry = entries[0];
                Utils.AddInfoUserAction("[-]: " + Localizator.Get("WIN_INFO_SHOW_ACTION_VOB_REMOVED")
                    + ". " + entry.ToString(), Theme.IsDark ? Color.FromArgb(255, 255, 255, 0) : Color.DarkRed);

                Helper.BeginUpdateFast(OrbisNeu.objTreeWin.globalTree);
                Helper.BeginUpdateFast(OrbisNeu.objTreeWin.quickTree);
                try
                {
                    RemoveChildNodesRecursive(entry);

                    globalEntries = globalEntries
                            .Where(pair => !pair.Value.toDelete)
                            .ToDictionary(pair=>pair.Key, pair=>pair.Value);

                    if (globalEntries.ContainsKey(vob))
                    {
                        Utils.Error("WTF? I have removed the vob with such key: " + Utils.ToHex(vob) + " " + entry.name);
                    }

                    if (entries.Count > 1)
                    {
                        Utils.Error("Warning! I found more than 1 entries with same Vob addr! Count: " + entries.Count);
                    }
                }
                finally
                {
                    Helper.EndUpdateFast(OrbisNeu.objTreeWin.quickTree);
                    Helper.EndUpdateFast(OrbisNeu.objTreeWin.globalTree);
                }
            }
            else
            {
                ConsoleEx.WriteLineGreen("OnVobRemove: no entry found for vob: " + Utils.ToHex(vob));
            }

            long tTree = sw.ElapsedMilliseconds;

            // if we have this vob in search result, remove it from list / interface
            if (ObjectsWin.searchResultVobsAddr.Contains(vob))
            {
                int index = ObjectsWin.searchResultVobsAddr.IndexOf(vob);

                if (index >= 0)
                {
                    //ConsoleEx.WriteLineRed("Remove vob at index: " + index);

                    ObjectsWin.searchResultVobsAddr.RemoveAt(index);
                    OrbisNeu.objectsWin.listBoxSearchResult.Items.RemoveAt(index);
                }
            }

            OrbisNeu.errorForm.OnRemoveVob(vob);
            OrbisNeu.vobList.OnVobDelete(vob);
            ObjectsWindow.CleanProps();

            long tMisc = sw.ElapsedMilliseconds;

            if (timing)
                ConsoleEx.WriteLineGreen("[REMOVE] OnVobRemove: vob=" + Utils.ToHex(vob)
                    + " scanMs=" + tScan
                    + " treeMs=" + (tTree - tScan)
                    + " miscMs=" + (tMisc - tTree)
                    + " totalMs=" + tMisc);

            ConsoleEx.WriteLineGreen("OnVobRemove: All vobs count: " + globalEntries.Count);
            countNodeView = 0;
            //CalcNodesCount(OrbisNeu.objTreeWin.globalTree.Nodes);
            //ConsoleEx.WriteLineGreen("All TreeView nodes count: " + countNodeView);
            
            //Console.WriteLine("=============================");
            

            if (OrbisNeu.objTreeWin.globalTree.SelectedNode != null)
            {
                OrbisNeu.objTreeWin.globalTree_AfterSelect(null, null);
            }
        }

       
        [DllExport]
        public static void OnVobInsert(uint vob, uint parent, int isNodeBlocked, int isSelect)
        {
            string name = Imports.Stack_PeekString();
            string className = Imports.Stack_PeekString();
            bool select = Convert.ToBoolean(isSelect);

            TreeNodeCollection nodes = OrbisNeu.objTreeWin.globalTree.Nodes;

          //  ConsoleEx.WriteLineYellow("\nOnVobInsert: " + name);
            int classNameFoundPos = -1;

            classNameFoundPos = CreateAndGetFolder(className);

            //ConsoleEx.WriteLineYellow(String.Format("OnVobInsert() -> className: {0} pos: {1}", className, classNameFoundPos));

            TreeEntry entry = new TreeEntry();


            entry.name = name;
            entry.parent = parent;
            entry.zCVob = vob;
            entry.className = className;
            entry.isLevel = entry.className == "zCVobLevelCompo";

            if (globalEntries.ContainsKey(vob))
            {
                TreeEntry stale = globalEntries[vob];

                // Address reuse during a removal batch (convert): the vob at this
                // address was removed earlier in the same batch - its entry is
                // still pending in globalEntries (OnVobRemove only queues it) -
                // and the new vob (SearchDoConvert: CreateNewInstance, same class
                // => same allocation size) got this address back from the heap.
                // This is NOT a real collision: drop the stale entry (tree node +
                // parent link) and insert the new vob in its place.
                if (pendingVobRemoves.Contains(vob))
                {
                    RemoveChildNodesRecursive(stale);
                    globalEntries.Remove(vob);
                }
                else
                {

                    string msg = "==============================\nError! Trying to add vob "
                        + Utils.ToHex(vob)
                        + ", but globalEntries already has this address!"
                        + "\nNewVob: " + stale.name
                        + " addr: zCVob = "
                        + Utils.ToHex(stale.zCVob)
                        + ", Parent: " + Utils.ToHex(stale.parent)
                        + ", ChildrenCount: " + stale.childs.Count
                        + ", ToDelete: " + stale.toDelete;


                    msg += "\nglobalEntries Count: " + globalEntries.Count.ToString();


                    countNodeView = 0;
                    CalcNodesCount(OrbisNeu.objTreeWin.globalTree.Nodes);


                    msg += "\nNodes Count: " + countNodeView.ToString();

                    if (stale.node != null)
                    {
                        msg += "\nnode.text: " + stale.node.Text;
                        msg += ", node.Tag: " + Utils.ToHex(Convert.ToUInt32(stale.node.Tag.ToString()));
                    }

                    if (stale.parentEntry != null)
                    {
                        msg += "\nparentEntryName: " + stale.parentEntry.name;
                        msg += ", parentEntryClassName: " + stale.parentEntry.className;
                        msg += ", parentEntryAddr: " + Utils.ToHex(stale.parentEntry.zCVob);
                    }

                    msg += "\n==============================";

                    Utils.Error(msg);

                    MessageBox.Show(msg);
                    return;
                }
            }

            globalEntries.Add(vob, entry);




            TreeEntry foundEntry = null;

            try
            {
                foundEntry = globalEntries[entry.parent];
            }
            catch
            {
                foundEntry = null;

                //ConsoleEx.WriteLineRed("C#: OnVobInsert. Can't found parent entry!");
                //Utils.WriteToFile("C#: OnVobInsert. Can't found parent entry!");
            }
            
            if (foundEntry != null)
            {
                entry.parentEntry = foundEntry;
                foundEntry.childs.Add(entry);
            }
            

            if (parent == 0)
            {
                TreeNode node = nodes[classNameFoundPos].Nodes.Add(name);
                node.Tag = vob;
                entry.node = node;
                ApplyNodeImage(className, node, true);

                
                if (select)
                {
                    OrbisNeu.objTreeWin.globalTree.SelectedNode = node;
                }
                else
                {
                    //ConsoleEx.WriteLineRed("No select parent == 0");
                }
               
                
                
                //Console.WriteLine("OnVobInsert globally: " + name + " parent: " + Utils.ToHex(parent) + " className: " + className);
            }
            else if (entry.parentEntry != null)
            {
                if (entry.parentEntry.node != null)
                {
                    TreeNode node = null;

                    if (entry.parentEntry.isLevel)
                    {
                        node = nodes[classNameFoundPos].Nodes.Add(name);
                    }
                    else
                    {
                        node = entry.parentEntry.node.Nodes.Add(name);
                    }

                    node.Tag = vob;
                    entry.node = node;
                    ApplyNodeImage(className, node, true);


                    if (select)
                    {
                        OrbisNeu.objTreeWin.globalTree.SelectedNode = node;
                    }
                    else
                    {
                        //ConsoleEx.WriteLineRed("No select");
                    }



                }
                else
                {

                    string msg = "OnVobInsert: parent node is null. Vob  "
                    + entry.parentEntry.name;


                    Utils.Error(msg);
                }

            }
            else
            {
                Utils.Error("OnVobInsert: parent entry is null. vob=" + Utils.ToHex(vob)
                    + " parent=" + Utils.ToHex(parent) + " class=" + className);
            }

            Utils.AddInfoUserAction("[+]: " + Localizator.Get("WIN_INFO_SHOW_ACTION_VOB_INSERTED") 
                + ". " + entry.ToString(), Theme.IsDark ? Color.FromArgb(255, 255, 255, 0) : Color.DarkRed);

            ConsoleEx.WriteLineGreen("Vobs count: " + globalEntries.Count);

            /*
            countNodeView = 0;
            CalcNodesCount(OrbisNeu.objTreeWin.globalTree.Nodes);
            ConsoleEx.WriteLineGreen("TreeView Nodes count: " + countNodeView);
            */
        }


       

        [DllExport]
        public static void AddGlobalEntry(uint vob, uint parent)
        {

            string name = Imports.Stack_PeekString();
            string className = Imports.Stack_PeekString();


            TreeNodeCollection nodes = OrbisNeu.objTreeWin.globalTree.Nodes;

            TreeEntry entry = new TreeEntry();

            entry.name = name;
            entry.parent = parent;

            entry.zCVob = vob;
            entry.className = className;
            entry.isLevel = entry.className == "zCVobLevelCompo";


            try
            {
                globalEntries.Add(vob, entry);

                if (IsWaypointReload)
                {
                    tempEntries.Add(vob, entry);
                }
            }
            catch
            {

                Utils.Error("AddGlobalEntry: Key exists!: Key: " + Utils.ToHex(vob) + ", Name: " + name + " Parent: " + Utils.ToHex(parent));
            }
            

            if (entry.parent == 0)
            {
                return;
            }

            TreeEntry foundEntry = null;

            try
            {
                foundEntry = globalEntries[entry.parent];
            }
            catch
            {
                foundEntry = null;

                Utils.Error("AddGlobalEntry: can't find entry.parent!: " + Utils.ToHex(vob) + ", Name: " + name + " Parent: " + Utils.ToHex(entry.parent));

            }
           

            if (foundEntry != null)
            {
                entry.parentEntry = foundEntry;
                foundEntry.childs.Add(entry);
            }
        }

        [DllExport]
        public static void OnRemoveGlobalParent()
        {
            var globalEntry = quickVobMan.GetGlobalParentNode();

            if (globalEntry != null && globalEntry.quickNode != null)
            {
                OrbisNeu.objTreeWin.quickTree.Nodes.Remove(globalEntry.quickNode);
                globalEntry.Clean();

            }
        }
    }
}
