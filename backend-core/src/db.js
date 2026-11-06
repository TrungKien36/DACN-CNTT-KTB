import { PrismaClient } from '@prisma/client';
import { PrismaPg } from '@prisma/adapter-pg';
if(!process.env.DATABASE_URL) throw Error('DATABASE_URL is required');
export const db=new PrismaClient({adapter:new PrismaPg({connectionString:process.env.DATABASE_URL})});
export async function transaction(work) {
  for(let i=0;i<3;i++) {
    try {return await db.$transaction(work,{isolationLevel:'Serializable'});}
    catch(e){if(e.code!=='P2034'||i===2) throw e;}
  }
}
