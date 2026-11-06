import { PrismaClient } from '@prisma/client';
import { PrismaPg } from '@prisma/adapter-pg';
import {wrapSqlServer} from './sqlserver-codec.js';
if(!process.env.DATABASE_URL) throw Error('DATABASE_URL is required');
const useSqlServer=process.env.DATABASE_PROVIDER==='sqlserver';
const SqlClient=useSqlServer?(await import('../sqlserver/node_modules/@prisma/client/default.js')).PrismaClient:null;
export const db=useSqlServer?wrapSqlServer(new SqlClient()):new PrismaClient({adapter:new PrismaPg({connectionString:process.env.DATABASE_URL})});
export async function transaction(work) {
  for(let i=0;i<3;i++) {
    try {return await db.$transaction(work,{isolationLevel:'Serializable'});}
    catch(e){if(e.code!=='P2034'||i===2) throw e;}
  }
}
