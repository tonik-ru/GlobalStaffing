import * as bigintConversion from 'bigint-conversion';
import BN from 'bn.js';

// BIGINT
// BIGINT
// BIGINT

export function bigintToUint8Array(bigint) {
    let hex = bigint.toString(16);
    if (hex.length % 2) {
        hex = '0' + hex; // Ensure even length hex string
    }

    // Calculate the length of the Uint8Array
    const byteArray = new Uint8Array((hex.length / 2) + (hex.length % 2));

    // Convert hex to Uint8Array
    for (let i = 0; i < hex.length / 2; i++) {
        byteArray[i + byteArray.length - hex.length / 2] = parseInt(hex.substr(i * 2, 2), 16);
    }

    // Check if an additional byte is needed to preserve the leading zero
    if (byteArray[0] & 0x80) {
        const extendedArray = new Uint8Array(byteArray.length + 1);
        extendedArray.set(byteArray, 1);
        return extendedArray;
    }

    return byteArray;
}

export function uint8ArrayToBigint(uint8Array) {
    let bigint = BigInt(0);
    for (let i = 0; i < uint8Array.length; i++) {
        bigint = (bigint << BigInt(8)) + BigInt(uint8Array[i]);
    }
    return bigint;
}

// BASE64
// BASE64
// BASE64

export function base64ToUint8Array(base64) {
    const binaryString = window.atob(base64); // Decode base64 to a binary string
    let len = binaryString.length;
    let bytes = new Uint8Array(len); // Create a typed array of the same length
    for (let i = 0; i < len; i++) {
        bytes[i] = binaryString.charCodeAt(i); // Populate the array with byte values
    }
    return bytes;
}

export function base64StringToArrayBuffer(base64) {
	if (!base64) return new ArrayBuffer(0);
	if (typeof base64 === 'string') {
		// base64url to base64
		base64 = base64.replace(/-/g, '+').replace(/_/g, '/');

		// base64 to Uint8Array
		if(!atob) {
			throw new Error('atob is not defined');
		}
		let str = atob(base64);
		let bytes = new Uint8Array(str.length);
		for (let i = 0; i < str.length; i++) {
			bytes[i] = str.charCodeAt(i);
		}
		base64 = bytes;
	}

	// Array to Uint8Array
	if (Array.isArray(base64)) {
		base64 = new Uint8Array(base64);
	}

	// Uint8Array to ArrayBuffer
	if (base64 instanceof Uint8Array) {
		base64 = base64.buffer;
	}

	// error if none of the above worked
	if (!(base64 instanceof ArrayBuffer)) {
		throw new TypeError('could not coerce to ArrayBuffer');
	}

	return base64;
}

export function arrayBufferToBase64(buffer) {
	if (!buffer) return '';
	// Array or ArrayBuffer to Uint8Array
	if (Array.isArray(buffer)) {
		buffer = Uint8Array.from(buffer);
	}

	if (buffer instanceof ArrayBuffer) {
		buffer = new Uint8Array(buffer);
	}

	// Uint8Array to base64
	if (buffer instanceof Uint8Array) {
		let str = '';
		let len = buffer.byteLength;

		for (let i = 0; i < len; i++) {
			str += String.fromCharCode(buffer[i]);
		}
		buffer = window.btoa(str);
	}

	if (typeof buffer !== 'string') {
		throw new Error('could not coerce to string');
	}

	// base64 to base64url
	// NOTE: "=" at the end of challenge is optional, strip it off here
	// buffer = buffer.replace(/\+/g, '-').replace(/\//g, '_').replace(/=*$/g, '');

	return buffer;
}

// BN
export function BNtoBigInt(bn:BN):bigint {
    if (typeof bn === 'bigint') return bn;
    return BigInt(bn.toString(10));
}
export function BNtoHex(bn:BN):string {
	return bn.toString(16);
}
export function hexToBN(hex:string):BN {
    const bigint = bigintConversion.hexToBigint(hex);
    return new BN(bigint);   
}

// BUFFER

export function arrayBufferToString(buff: ArrayBuffer) {
	return String.fromCharCode.apply(null, new Uint16Array(buff) as unknown as number[]);
}

export function stringToArrayBuffer(str: string) {
	const buff = new ArrayBuffer(str.length*2) // Because there are 2 bytes for each char.
	const buffView = new Uint16Array(buff);
	for(let i = 0, strLen = str.length; i < strLen; i++) {
		buffView[i] = str.charCodeAt(i);
	}
	return buff;
}


// HEX
export function hexStringToArrayBuffer(hexString) {
    // remove the leading 0x
    hexString = hexString.replace(/^0x/, '');
    
    // ensure even number of characters
    if (hexString.length % 2 != 0) {
        console.log('WARNING: expecting an even number of characters in the hexString');
    }
    
    // check for some non-hex characters
    var bad = hexString.match(/[G-Z\s]/i);
    if (bad) {
        console.log('WARNING: found non-hex characters', bad);    
    }
    
    // split the string into pairs of octets
    var pairs = hexString.match(/[\dA-F]{2}/gi);
    
    // convert the octets to integers
    var integers = pairs.map(function(s) {
        return parseInt(s, 16);
    });
    
    var array = new Uint8Array(integers);
    
    return new Uint8Array(array.buffer);
}

export function hex2bin(hex){
    return (parseInt(hex, 16).toString(2)).padStart(8, '0');
}