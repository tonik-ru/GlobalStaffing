import { writable, get } from 'svelte/store';
import fetch, { refreshToken } from '../../../services/utilities/fetch';
import clone from 'just-clone';
import { MultiUpdateStore, UpdateStore, accounts, publicTokens, accountLocale } from '../../../services/utilities/stores';
import { FormatString, round } from '../../../services/utilities/format';

import { ModalCreate } from '../../modals/modalHandler';

const updateStore = new UpdateStore;
const multiUpdateStore = new MultiUpdateStore;
const modal = new ModalCreate;

const MinersMethods = {
    ui: {
    },
    miners: {
        assets: [],
        nfts: [],
        edit: {
            edit: false,
            data: undefined
        }
    },
    objects: {
  }
}
export const MinersInterface = writable(clone(MinersMethods));

export class Miners {

    loadAssets = async () => {
        const response = await fetch.POSTJSON("getNFTAsset", {});
        if (response.ok) {
            let res = await response.json();
            updateStore.store = MinersInterface;
            updateStore.object = "miners"
            updateStore.value = res;
            updateStore.update();
        }
    }

    editMiner = async (miner) => {
        let minerEdit = {
            edit: true,
            data: miner
        }
        multiUpdateStore.store = MinersInterface;
        multiUpdateStore.set = [
            {object: "miners", key:"edit", value: minerEdit}
        ];
        multiUpdateStore.update();

    }



   
}