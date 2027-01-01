using System.Linq;
using System;
using System.Collections.Generic;
using Elements.Data;

namespace Elements
{
	public class InventoryController
	{
		private Dictionary<int, InventoryData> itemDictionary = new Dictionary<int, InventoryData>();
		private Dictionary<int, InventoryData> equipDictionary = new Dictionary<int, InventoryData>();
		private Dictionary<int, InventoryData> caravanItemDictionary = new Dictionary<int, InventoryData>();
		private Dictionary<int, InventoryData> caravanTreasureDictionary = new Dictionary<int, InventoryData>();
		private Dictionary<int, InventoryData> caravanDishDictionary = new Dictionary<int, InventoryData>();
		private Dictionary<int, InventoryData> labyrinthTicketDictionary = new Dictionary<int, InventoryData>();
		private Dictionary<int, InventoryData> labyrinthRelicDictionary = new Dictionary<int, InventoryData>();
		private Dictionary<int, InventoryData> labyrinthAlphaRupeeDictionary = new Dictionary<int, InventoryData>();
		private Dictionary<int, InventoryData> labyrinthTreasureBoxDictionary = new Dictionary<int, InventoryData>();
		private Dictionary<eInventoryType, Dictionary<int, InventoryData>> inventoryTypeToDictionary;
		private Dictionary<int, ExtraEquipPair> extraEquipDictionary = new Dictionary<int, ExtraEquipPair>();
		[global::OpenPCR.Migration("760225b3-f365-4b5e-93e1-02ea01ee7b4e")]
		public InventoryController()
		{
			inventoryTypeToDictionary = new Dictionary<eInventoryType, Dictionary<int, InventoryData>>
			{
				{ eInventoryType.Item, itemDictionary },
				{ eInventoryType.Equip, equipDictionary },
				{ eInventoryType.CaravanItem, caravanItemDictionary },
				{ eInventoryType.CaravanTreasure, caravanTreasureDictionary },
				{ eInventoryType.CaravanDish, caravanDishDictionary },
				{ eInventoryType.LabyrinthTicket, labyrinthTicketDictionary },
				{ eInventoryType.LabyrinthRelic, labyrinthRelicDictionary },
				{ eInventoryType.AlphaRupee, labyrinthAlphaRupeeDictionary },
				{ eInventoryType.LabyrinthTreasureBox, labyrinthTreasureBoxDictionary }
			};
		}

		[global::OpenPCR.Migration("8de82ad2-c1c4-4567-a78f-1bd81fd8754b")]
		public ExtraEquipPair SearchExtraEquip(int _serialId)
		{
			extraEquipDictionary.TryGetValue(_serialId, out var value);
			return value;
		}
	}
}
