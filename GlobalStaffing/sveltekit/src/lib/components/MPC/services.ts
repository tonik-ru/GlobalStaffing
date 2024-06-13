
import { eStatus, eExchangeTypes, eProxyStateTypes, eAccountType, eWalletType, eAppLockType } from '$lib/services/misc/types';
/* eslint-disable @typescript-eslint/no-unused-vars */
import { writable, get } from 'svelte/store';

export class MPCGenerate {
	generating: boolean = false;
	SessionUuid: string = '';
}

export class MPCKeysExport {

}

export class MPCKeysImport {
    
}

export const MPCWalletCreateInterface = writable(new MPCGenerate);
export const MPCKeysExportInterface= writable(new MPCKeysExport);
export const MPCKeysImportInterface = writable(new MPCKeysImport);