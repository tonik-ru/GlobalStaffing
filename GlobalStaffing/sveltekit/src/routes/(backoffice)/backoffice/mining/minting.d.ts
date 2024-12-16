import { eViewType } from "$lib/services/misc/types";

declare global {
    namespace Workers {
        interface CustomView {
            id: number;
            name: string;
            viewType: eViewType;
            data: CustomViewDetail[];
            createDate: string;
        }   

        interface GetCustomViewsInput {
            type: eViewType;
        }
    }
}

