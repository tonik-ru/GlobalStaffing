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
        assets  : [],
        nfts    : [],
        edit    : {
            edit: false,
            data: undefined,
            newImages: []
        },
        tags        : []
    },
    objects: {
  }
}
export const MinersInterface = writable(clone(MinersMethods));

export class Miners {

    loadedTags = [];

    searchID = undefined;

    loadAssets = async () => {

        let passOBJ = {};
        passOBJ["searchID"] = this.searchID;
        passOBJ["itemPerPage"] = 299;

        const response = await fetch.POSTJSON("getNFTAsset", passOBJ);
        if (response.ok) {
            let res = await response.json();
            this.searchID = res.searchID;
            updateStore.store = MinersInterface;
            updateStore.object = "miners"
            updateStore.value = res;
            updateStore.update();
        }

        await this.loadTags();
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

    saveMiner = async () => {
        const _MinersInterface = get(MinersInterface);

        let images = _MinersInterface.miners.edit.newImages;
        let imagesData = []
        if (images.length > 0) {
            for (let i of images) {
                let img = i.blob.split(",")[1];
                imagesData.push(encodeURIComponent(img))
            }
        }

        const response = await fetch.POSTJSON("saveNFTAsset", { assets: [{ ..._MinersInterface.miners.edit.data, imagesData:imagesData, status: 3 }] });
        if (response.ok) {
             let minerEdit = {
                edit: false,
                data: undefined
            }
            multiUpdateStore.store = MinersInterface;
            multiUpdateStore.set = [
                {object: "miners", key:"edit", value: minerEdit}
            ];
            multiUpdateStore.update();

            modal.modalType = "success"
            modal.modalTitle = "Worker Updated"
            modal.modalOpen = true
            modal.create();

        }
        
    }

    // openTags = async () => {
    //     const _MinersInterface = get(MinersInterface);
    //     _MinersInterface.miners.newTags = [..._MinersInterface.miners.tags] ;
    //     _MinersInterface.ui.editTags = true;
    //     multiUpdateStore.store = MinersInterface;
    //     multiUpdateStore.set = [
    //         {object: "miners", value: _MinersInterface.miners},
    //         {object: "ui", value: _MinersInterface.ui}
    //     ];
    //     multiUpdateStore.update();
    // }

    loadTags = async () => {

        const tags = await fetch.POSTJSONSILENT("getNFTAssetTags", {});
        if (tags.ok) {
            let resTags = await tags.json();
            updateStore.store = MinersInterface;
            updateStore.object = "miners"
            updateStore.key = "tags"
            updateStore.value = resTags;
            updateStore.update();
            this.loadedTags = clone(resTags)
            return resTags;
        }
    }

    addNewTag = async (tag) => {
        if (!tag) return;
        const _MinersInterface = get(MinersInterface);
        let existingTags = _MinersInterface.miners.tags;
        if (existingTags.filter(t => t === tag).length > 0) return;
        let newTag = {id:-1, tag: tag, status: 2};

        const tags = await fetch.POSTJSON("saveNFTAssetTag", newTag);
        if (tags.ok) {
            await this.loadTags();
        }
    }

    deleteTag = async tag => {
        let deleteTag = {ID:tag.ID, Value:"", status: 4};
        const tags = await fetch.POSTJSON("saveNFTAssetTag", deleteTag);
        if (tags.ok) {
            await this.loadTags();
        }
    }

    updateTag = async tag => {
        if (!tag) return;
        if (this.loadedTags.length > 0 && this.loadedTags.filter(t => t.Value === tag.Value).length > 0) return;

        let updateTag = {...tag, status: 3};
        const tags = await fetch.POSTJSON("saveNFTAssetTag", updateTag);
        if (tags.ok) 
            await this.loadTags();
    }

   
}