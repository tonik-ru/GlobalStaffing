export class BroadcastService {
	pollForBroadcasts = async (partyNum: number, n: number, round: string, senderUuid: string): Promise<string[]> => {
		const res: string[] = [];
		for (let i = 1; i <= n; i++) {
			if (i === partyNum) continue;
			const key = `${i}-${round}-${senderUuid}`;
			//const val = //await dealer to return the broadcast send key payload
			const val = '1234';
			if (val) {
				res.push(val);
			}
		}
		return res;
	};
}
