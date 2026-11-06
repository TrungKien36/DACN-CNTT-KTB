import {db} from '../src/db.js';

try {
  console.log('Courses:', await db.course.count());
  console.log('Questions:', await db.question.count());
  console.log('PASS: Database queries completed successfully.');
} finally {
  await db.$disconnect();
}
