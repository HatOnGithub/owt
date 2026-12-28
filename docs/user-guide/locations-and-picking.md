# Locations and picking

[Guide index](README.md)

## Browse bins and locations

1. Open **Bins and locations**.
2. Choose a **Warehouse**. **All bins** shows its full QR-managed inventory, including items without a location. Type in **Search bins** to narrow the bin choices, then choose a **Bin** to filter its contents. Select **All bins** again to clear the bin filter.
3. Review tracked items and product totals for generic units, container units and unknown containers.
4. Select an item or native product link for more detail.
5. Use **Print bin inventory** or **Print warehouse inventory** to print the selected scope.

**Warehouse stock comparison** shows QR observations alongside native stock. Viewing or printing this page does not adjust stock. Investigate differences before using a stock-changing workflow.

Location labels remain separate from QR item labels. Select **Print bin labels** for location QR labels, or **Print bin inventory** for a contents report with the selected location's QR. Scan a location label to open current contents, then select **Refresh contents** to reload them. During a move, **Scan destination bin** selects the location and shows its current contents. The same location-level definitions and validation apply to manual entry and scanned destinations.

## Pack and move physical bins

1. Open **Physical bins**, name a new bin and select its current warehouse and location levels.
2. Select **Create physical bin**, then print its permanent QR label.
3. Select **Pack or unpack items**, scan item labels and select **Pack selected items**. Items must already be at the bin's current location. Packing changes membership without changing stock.
4. Select **Scan destination bin** or fill in the destination warehouse and location levels. Review the destination contents and select **Confirm bin move**.
5. Each packed item moves through its normal native stock operation. Interrupted moves retain their original destination and lock packed items against conflicting work. Reconcile pending item operations, then select **Resume bin move**; completed items are skipped.

The bin retains its permanent QR identity when it moves. Scanning its QR opens current contents; scanning it in the Move workflow opens the bin's move page. Moving an item separately, changing its location, checking it out or fully consuming it removes its membership. Location definitions used by a physical bin remain protected even when the bin is empty.

## Report by location level

1. Choose a **Warehouse** on **Bins and locations**.
2. Under **Report by level**, select a configured level, such as Aisle, Rack or Shelf.
3. Choose a **Level value**. For example, selecting Aisle A includes items on every shelf and bin in that aisle. Selecting Shelf 2 includes that shelf value across the warehouse.
4. Review the tracked items and product totals, then select **Print location report** for the same selection.
5. Choose **All values** to see the full warehouse again, or **Exact bin / whole warehouse** to return to the searchable bin selector.

Reports match saved level identities and values, independently of label formatting. Items with no value for the selected level are excluded from that level's report. Viewing and printing reports requires read access; location management permission is not needed. The stock comparison remains warehouse-wide.

## Adjust the local location display

1. Choose the warehouse on **Bins and locations**.
2. If **Location label format** is available, choose which location levels to show.
3. Set the separators and **Show warehouse** option.
4. Select **Save format**.

These settings change the displayed location format only. The full stored Open Warehouse Tracker location remains intact.

## Generate a picking sheet

1. Open **Picking**.
2. Choose **Order type**: **Customer order** or **Manufacturing order**, then search and select the exact order. The choices depend on your native Dolibarr read permissions; QR management permission is not required to view or print a sheet.
3. Choose the **Warehouse**.
4. Select **Generate preview**.
5. Review the proposed bins, products, QR entries and quantities. Item and product links open their details.
6. Select **Print / Save as PDF** to take the sheet to the warehouse.

For customer orders, the sheet uses requested quantities minus consumption already recorded by Open Warehouse Tracker for that order, including pending picks. It does not use Dolibarr's remaining unshipped balance or reserve stock. Returns do not automatically reopen the allowance because they do not identify the order to credit. Record actual stock actions through the appropriate workflow.

For manufacturing orders, the sheet uses the planned component lines marked **to consume** on the order. Quantities are already scaled by Dolibarr; they are not multiplied by the finished-product quantity again. Finished products and recorded consumption/production lines are excluded. Previous consumption is not subtracted from the plan. Repeated component lines share available QR quantities, and shortages appear as **Not allocated**. Draft orders without component lines show an empty-preview message; configure the components in Dolibarr first.

## Save and resume a customer-order pick list

Select **Save pick list** to retain the requested product quantities and source warehouse. **Saved pick lists** shows requested, QR-picked, pending, manually fulfilled and remaining quantities, with open, in-progress and completed statuses. Lists survive refreshes and service restarts. There is one saved list per customer order, with quantities captured when first saved. Manufacturing-order sheets remain planning previews.

Use **Resume picking**, or **Pick with scanner safeguards** from a customer-order preview, to open consumption against that order. Loading a list also saves it. Only allocated QR labels in the selected warehouse are accepted, and quantities cannot exceed the allocation. The server checks again when committing each item, counting other operators' completed and pending picks. Reload when allocations change. Scanner checks also reject items ineligible for the selected workflow.

## Reserve registered tracked items for a customer order

1. Create the customer order and its product quantities in Dolibarr.
2. In **Picking**, select the customer order and source warehouse, then select **Reserve items for order**. The same action is available on saved pick lists.
3. Select **Load pick list**, then scan the OWT labels of the registered tracked items. Any available serial matching an outstanding product can be selected; reservations are not restricted to the preview's proposed QR labels. Unregistered labels and generic/container items cannot be reserved.
4. Review the selection and select **Confirm operation**. The entire selection is reserved together; a rejected item leaves the selection unchanged. Reserving does not change stock, create shipments or mark the order delivered.
5. **Saved pick lists** shows the reserved quantities and individual items. Select **Release reservation** beside an item to make it available again. Reservations survive refreshes and service restarts.

Reserved items are excluded from other OWT order proposals, moves, employee checkout and metadata edits. The order's picking proposal prioritizes its own reserved items. **Resume picking** consumes the selected items for that order through the normal stock workflow. A reservation is retained while its stock operation is pending and is cleared only when consumption completes; reconcile an uncertain operation before releasing it. Reserving and releasing require the Picking permission and native customer-order access; consuming additionally requires the existing consumption/stock permissions.

Reservations apply within OWT. Native Dolibarr pages and other modules can still change stock; refresh before picking. They do not automatically create a native shipment or track its fulfillment. Release reservations when an order is cancelled or its quantities change. Saved pick-list quantities remain the original snapshot; reservation and consumption writes additionally check current order requirements and count completed/pending OWT consumption across warehouses.

### Native orders and generated PDFs

Open the customer order's **Reserved / issued items** tab to see its registered items, serial numbers and current status. The native product lines, quantities, prices and totals stay unchanged.

When a user with OWT inventory access and the **Print labels and inventory reports** permission generates a native sales-order PDF, OWT adds reserved and issued serials below the corresponding product description. Assignments are shown once per product, labelled as order totals when the same product appears on several lines. Issued serials come from completed OWT consumption recorded against that order.

Native packing/delivery-note PDFs show only registered serials present in that shipment's selected native batches, or explicitly consumed against that shipment in OWT. Select the serials on the native shipment before generating its PDF. A partial shipment does not inherit all reservations from its source order, and reserving items does not create shipment batch assignments. PDF generation stops if OWT cannot load authorized serial assignments or their count exceeds the shipment quantity.

Regenerate PDFs after reserving, releasing or issuing items; saved PDF files are not updated automatically. Keep product descriptions enabled in PDF generation options. Users without the required OWT permissions generate the normal native PDF without OWT serial annotations. Custom PDF models must call Dolibarr's standard `beforePDFCreation` hook and render product descriptions.

## Complete a list using untracked stock

Release any order reservations before completing a list manually.

When remaining quantities have been supplied from stock outside QR tracking, select **Complete manually**, enter a reason and select **Confirm manual completion**. This records the remaining quantities as manually fulfilled, retaining the user, time and reason. It does not register items or post stock movements; record any required native stock adjustment separately in Dolibarr. Resolve pending picks before completing manually. Completed lists cannot be picked again through the guarded workflow.

## Open QR entries from Dolibarr

1. Open a product, warehouse or lot/serial card in Dolibarr.
2. Select its **QR entries** tab or action to view related QR items. The warehouse menu also provides **QR entries** near the location actions.
3. Select a QR entry to open its detail page.

Employee cards link to current QR loans. Customer orders, manufacturing orders and shipment cards link to QR entries with saved transaction references. Related lists respect your native Dolibarr permissions.

## Configure internal locations

1. Open **Bins and locations** and choose the warehouse.
2. Under **Location levels**, edit each level name in its numbered row. Select **Add level** for another row, such as Rack or Shelf, then **Save location levels**. Up to eight levels are supported. Blank and duplicate names must be corrected before saving. Unsaved new rows can be removed; existing identities and options are retained. Save before assigning items. A new warehouse starts with a single free-text **Location** field.
3. Choose a **Data type** per row: **Text** for free-form values, **Number** for numeric values, **Letters (A–Z)** for letter choices, or **Option list** for named choices. New letter levels start with A–Z; add AA, AB or other letter sequences if needed. For option lists, enter one option per line. Numeric values are checked when assigning a location.
4. You can append levels later. Datatypes can only change while that specific level has no saved assignments; existing option identities and locations are preserved. Levels already in use cannot be removed. For imported lists, use **Add location options** to add values without changing existing option identities.
5. To assign or change a location, select **Change location** beside an item, edit its location values and save. To move stock to another warehouse, use the scanner's **Move** action instead.
6. Native warehouse cards have a **Locations** link and tab. Product and serial/lot cards link to their QR entries, where **Change location** opens the same editor. The native serial list also links directly to associated QR items.

Definitions and assignments are saved in Open Warehouse Tracker's service database. Dolibarr owns warehouse stock, quantities and serial/lot identities. A native stock move to a different warehouse clears the old QR location; assign a location in the new warehouse.

## Import existing locations once

With an administrator account and the old location module still available, select **Import Binloc locations** before configuring those warehouses in Open Warehouse Tracker. The import copies definitions and assignments for QR-associated lots, preserving warehouses already configured in Open Warehouse Tracker. It rejects mismatched stock warehouses or an import with no new warehouses, and rolls back on failure. Verify the result before disabling Binloc. Future location edits are internal and are not written back to Binloc.
