<?php
/** Read-only serial assignments for native orders and shipment documents. */
if (!defined('DOL_DOCUMENT_ROOT')) {
    exit();
}

/** Use explicit shipment batches/references, never the source order's entire reservation. */
function owt_document_serials($document, $items) {
    $shipment = $document->element === 'shipping';
    $kind = $shipment ? 'shipment' : 'salesorder';
    $batches = [];
    $quantities = [];
    foreach ($document->lines as $line) {
        $pid = (int) ($line->fk_product ?? 0);
        $quantity = $shipment ? $line->qty_shipped ?? ($line->qty ?? 0) : $line->qty ?? 0;
        $quantities[$pid] = ($quantities[$pid] ?? 0) + max(0, (float) $quantity);
        if ($shipment) {
            foreach ($line->detail_batch ?? [] as $batch) {
                if ((float) ($batch->qty ?? 0) > 0) {
                    $batches[$pid][(string) ($batch->batch ?? '')] = true;
                }
            }
        }
    }
    $groups = [];
    foreach ($items as $code => $item) {
        $pid = (int) ($item['product_id'] ?? 0);
        $serial = trim((string) ($item['serial'] ?? ''));
        if (($item['type'] ?? '') !== 'tracked' || $serial === '' || !isset($quantities[$pid])) {
            continue;
        }
        $issued = false;
        foreach ($item['consumption_log'] ?? [] as $entry) {
            if (
                ($entry['kind'] ?? '') === 'consume' &&
                ($entry['reference_type'] ?? '') === $kind &&
                (int) ($entry['reference_id'] ?? 0) === (int) $document->id &&
                (int) ($entry['quantity'] ?? 0) > 0
            ) {
                $issued = true;
                break;
            }
        }
        if ($shipment) {
            $batch = (string) ($item['native_batch'] ?? '');
            $status =
                isset($batches[$pid][$batch !== '' ? $batch : $serial]) || $issued
                    ? 'OWTShipmentSerials'
                    : '';
        } else {
            $reservation = (array) ($item['reservation'] ?? []);
            $status =
                (int) ($reservation['order_id'] ?? 0) === (int) $document->id
                    ? 'OWTOrderReservedSerials'
                    : ($issued
                        ? 'OWTOrderIssuedSerials'
                        : '');
        }
        if ($status !== '') {
            $groups[$pid][$status][$code] = $serial;
        }
    }
    foreach ($groups as $pid => &$statuses) {
        foreach ($statuses as &$serials) {
            natcasesort($serials);
            $serials = array_values($serials);
        }
        unset($serials);
        if ($shipment && count($statuses['OWTShipmentSerials'] ?? []) > $quantities[$pid]) {
            throw new DomainException(
                owt_t('Shipment serial assignments exceed the shipment quantity'),
            );
        }
    }
    unset($statuses);
    return $groups;
}

/** Append once per product: reservations belong to the order, not a particular duplicate line. */
function owt_document_lines($document, $groups, $outputlangs) {
    $lines = [];
    $outputlangs->load('owt@owt');
    foreach ($document->lines as $original) {
        $line = clone $original;
        $pid = (int) ($line->fk_product ?? 0);
        if (!empty($groups[$pid])) {
            $details = [];
            foreach ($groups[$pid] as $status => $serials) {
                $details[] =
                    '<strong>' .
                    owt_h($outputlangs->transnoentitiesnoconv($status)) .
                    ':</strong> ' .
                    implode(', ', array_map('owt_h', $serials));
            }
            $description = dol_htmlentitiesbr(
                !empty($line->desc) ? $line->desc : $line->description ?? '',
                1,
            );
            $line->desc =
                $description . ($description !== '' ? '<br>' : '') . implode('<br>', $details);
            if (property_exists($line, 'description')) {
                $line->description = $line->desc;
            }
            unset($groups[$pid]);
        }
        $lines[] = $line;
    }
    return $lines;
}
